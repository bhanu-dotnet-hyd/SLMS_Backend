using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using InventoryService.Data;
using MassTransit;
using Shared;
using Microsoft.AspNetCore.Identity;
using Shared.Repository;
using InventoryService.Repositories;
using Microsoft.OpenApi.Models;
using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;
using InventoryService.Security;
using Microsoft.AspNetCore.Authentication;

var builder = WebApplication.CreateBuilder(args);

// Configuration
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "InventoryService API", Version = "v1" });

    var securityScheme = new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Description = "Enter 'Bearer {token}'",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Reference = new OpenApiReference
        {
            Type = ReferenceType.SecurityScheme,
            Id = "Bearer"
        }
    };

    c.AddSecurityDefinition("Bearer", securityScheme);
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        { securityScheme, new string[] { } }
    });
});

// DB
var inventoryConn = builder.Configuration.GetConnectionString("InventoryConnection") ?? throw new System.Exception("Missing connection string");
builder.Services.AddDbContext<InventoryDbContext>(options =>
    options.UseSqlServer(inventoryConn));

// Identity
builder.Services.AddIdentity<IdentityUser, IdentityRole>()
    .AddEntityFrameworkStores<InventoryDbContext>()
    .AddDefaultTokenProviders();

// Register repository wrapper and shared components
builder.Services.AddScoped(typeof(IRepository<>), typeof(Shared.Repository.EfRepository<>));
builder.Services.AddScoped<IUnitOfWork>(sp => new Shared.Repository.UnitOfWork(sp.GetRequiredService<InventoryDbContext>()));
builder.Services.AddScoped<IRepositoryWrapper, RepositoryWrapper>();

// Add claims transformation to ensure role claims are present
builder.Services.AddScoped<IClaimsTransformation, RoleClaimsTransformation>();

// MassTransit (RabbitMQ)
var rabbitHost = builder.Configuration["RabbitMq:Host"] ?? "localhost";
var rabbitUser = builder.Configuration["RabbitMq:Username"] ?? "guest";
var rabbitPass = builder.Configuration["RabbitMq:Password"] ?? "guest";

builder.Services.AddMassTransit(cfg =>
{
    cfg.SetKebabCaseEndpointNameFormatter();
    cfg.UsingRabbitMq((context, rmq) =>
    {
        rmq.Host(rabbitHost, h =>
        {
            h.Username(rabbitUser);
            h.Password(rabbitPass);
        });
    });
});

// JWT Auth
var keyBytes = Encoding.ASCII.GetBytes(builder.Configuration["Jwt:Key"] ?? "fallback_dev_key_should_be_long_enough_1234567890");
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
}).AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = false;
    options.SaveToken = true;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(keyBytes),
        ValidateIssuer = false,
        ValidateAudience = false,
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero,
        // token uses 'sub' and 'role'
        NameClaimType = JwtRegisteredClaimNames.Sub,
        RoleClaimType = "role"
    };

    options.Events = new JwtBearerEvents
    {
        OnMessageReceived = ctx =>
        {
            Console.WriteLine("Inventory Jwt OnMessageReceived: " + ctx.Request.Headers["Authorization"].ToString());
            return Task.CompletedTask;
        },
        OnTokenValidated = ctx =>
        {
            Console.WriteLine("Inventory Jwt OnTokenValidated");
            return Task.CompletedTask;
        },
        OnAuthenticationFailed = ctx =>
        {
            Console.WriteLine("Inventory Jwt OnAuthenticationFailed: " + ctx.Exception?.Message);
            return Task.CompletedTask;
        }
    };
});

builder.Services.AddAuthorization();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.RoutePrefix = string.Empty;
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "InventoryService API v1");
    });
}

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();
    db.Database.Migrate();

    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();

    var roles = new[] { "Admin", "Finance", "Auditor", "User" };
    foreach (var r in roles)
    {
        if (!await roleManager.RoleExistsAsync(r))
        {
            await roleManager.CreateAsync(new IdentityRole(r));
        }
    }

    var adminUser = await userManager.FindByNameAsync("admin");
    if (adminUser == null)
    {
        adminUser = new IdentityUser { UserName = "admin", Email = "admin@local" };
        var res = await userManager.CreateAsync(adminUser, "Password123");
        if (res.Succeeded)
        {
            await userManager.AddToRoleAsync(adminUser, "Admin");
        }
    }

    if (!db.Licenses.Any())
    {
        var l1 = new InventoryService.Models.License
        {
            LicenseId = Guid.NewGuid(),
            ProductName = "Contoso Office",
            Vendor = "Contoso",
            LicenseType = "per_user",
            TotalEntitlements = 100,
            Assigned = 10,
            Available = 90,
            PurchaseDate = DateTime.UtcNow.AddYears(-1),
            ExpiryDate = DateTime.UtcNow.AddYears(1),
            Cost = 12000m,
            Currency = "USD",
            Notes = "Enterprise agreement"
        };

        var l2 = new InventoryService.Models.License
        {
            LicenseId = Guid.NewGuid(),
            ProductName = "FabricDB",
            Vendor = "Fabrikam",
            LicenseType = "per_device",
            TotalEntitlements = 200,
            Assigned = 5,
            Available = 195,
            PurchaseDate = DateTime.UtcNow.AddYears(-2),
            ExpiryDate = null,
            Cost = 50000m,
            Currency = "USD",
            Notes = "Perpetual"
        };

        db.Licenses.AddRange(l1, l2);
        db.SaveChanges();

        var d1 = new InventoryService.Models.Device
        {
            DeviceId = Guid.NewGuid(),
            Hostname = "DESKTOP-01",
            OwnerUserId = "user1",
            LastSeen = DateTime.UtcNow,
            InstalledSoftware = new List<InventoryService.Models.InstalledSoftware>
            {
                new InventoryService.Models.InstalledSoftware
                {
                    Id = Guid.NewGuid(),
                    ProductName = l1.ProductName,
                    Version = "2303",
                    InstallDate = DateTime.UtcNow.AddMonths(-2),
                    LicenseId = l1.LicenseId
                }
            }
        };

        var d2 = new InventoryService.Models.Device
        {
            DeviceId = Guid.NewGuid(),
            Hostname = "SRV-DB-01",
            OwnerUserId = "svc_db",
            LastSeen = DateTime.UtcNow,
            InstalledSoftware = new List<InventoryService.Models.InstalledSoftware>
            {
                new InventoryService.Models.InstalledSoftware
                {
                    Id = Guid.NewGuid(),
                    ProductName = l2.ProductName,
                    Version = "1.0",
                    InstallDate = DateTime.UtcNow.AddYears(-1),
                    LicenseId = null
                }
            }
        };

        db.Devices.AddRange(d1, d2);
        db.SaveChanges();

        var publisher = scope.ServiceProvider.GetService<MassTransit.IPublishEndpoint>();
        if (publisher != null)
        {
            foreach (var device in new[] { d1, d2 })
            {
                foreach (var s in device.InstalledSoftware)
                {
                    var ev = new SoftwareInstalledEvent(device.DeviceId, s.LicenseId, s.ProductName, s.Version, s.InstallDate);
                    await publisher.Publish(ev);
                }
            }
        }
    }
}

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
