using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using InventoryService.Data;
using MassTransit;
using Microsoft.AspNetCore.Identity;
using Shared.Repository;
using InventoryService.Repositories;
using Microsoft.OpenApi.Models;
using InventoryService.Models;
using Shared;
using System.Security.Claims;

var builder = WebApplication.CreateBuilder(args);

// =========================
// 1. CONTROLLERS + SWAGGER
// =========================
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "InventoryService API",
        Version = "v1"
    });

    // Enable "Authorize" button in Swagger
    var securityScheme = new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Description = "Enter: Bearer {your JWT token}",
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
        { securityScheme, new string[] {} }
    });
});

// ==============
// 2. DATABASE
// ==============
var inventoryConn = builder.Configuration.GetConnectionString("InventoryConnection")
    ?? throw new Exception("Missing connection string");

builder.Services.AddDbContext<InventoryDbContext>(options =>
    options.UseSqlServer(inventoryConn));


// =======================
// 3. IDENTITY + ROLES
// =======================
builder.Services.AddIdentity<IdentityUser, IdentityRole>(options =>
{
    options.Password.RequireDigit = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireNonAlphanumeric = false;
})
.AddEntityFrameworkStores<InventoryDbContext>()
.AddDefaultTokenProviders();


// =======================
// 4. JWT AUTHENTICATION
// =======================
var jwtKey = builder.Configuration["Jwt:Key"]
    ?? "DEV_ONLY_FALLBACK_KEY_CHANGE_IN_PRODUCTION_1234567890";

var keyBytes = Encoding.UTF8.GetBytes(jwtKey);

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;

})
.AddJwtBearer(options =>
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

        NameClaimType = ClaimTypes.Name,
        RoleClaimType = ClaimTypes.Role
    };
});

builder.Services.AddAuthorization();


// =======================
// 5. REPOSITORY PATTERN
// =======================
builder.Services.AddScoped(typeof(IRepository<>), typeof(EfRepository<>));
builder.Services.AddScoped<IUnitOfWork>(sp =>
    new UnitOfWork(sp.GetRequiredService<InventoryDbContext>()));
builder.Services.AddScoped<IRepositoryWrapper, RepositoryWrapper>();


// =======================
// 6. MASS TRANSIT (RabbitMQ)
// =======================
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


// =======================
// 7. BUILD APPLICATION
// =======================
var app = builder.Build();


// =======================
// 8. ENABLE SWAGGER
// =======================
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}


// =======================
// 9. AUTO MIGRATION + SEEDING
// =======================
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();
    await db.Database.MigrateAsync();

    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

    // Create default roles
    string[] defaultRoles = { "Admin", "Finance", "Auditor", "User" };
    foreach (string role in defaultRoles)
        if (!await roleManager.RoleExistsAsync(role))
            await roleManager.CreateAsync(new IdentityRole(role));

    // Create Admin user
    var adminUser = await userManager.FindByNameAsync("admin");
    if (adminUser == null)
    {
        adminUser = new IdentityUser
        {
            UserName = "admin",
            Email = "admin@local"
        };

        var result = await userManager.CreateAsync(adminUser, "Password123!");

        if (result.Succeeded)
            await userManager.AddToRoleAsync(adminUser, "Admin");
    }
}


// =======================
// 10. MIDDLEWARE PIPELINE
// =======================
app.UseAuthentication();
app.UseAuthorization();
app.UseStaticFiles();
app.MapControllers();
app.Run();
