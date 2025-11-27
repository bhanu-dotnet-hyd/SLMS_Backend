using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using ComplianceService.Data;
using MassTransit;
using Shared.Repository;
using ComplianceService.Repositories;
using Microsoft.OpenApi.Models;
using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;

var builder = WebApplication.CreateBuilder(args);

// Controllers
builder.Services.AddControllers();

// Swagger + JWT
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "ComplianceService API", Version = "v1" });

    var securityScheme = new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Description = "Enter 'Bearer {token}'",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
    };

    c.AddSecurityDefinition("Bearer", securityScheme);
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        { securityScheme, new string[] { } }
    });
});

// DB Context
var complianceConn = builder.Configuration.GetConnectionString("ComplianceConnection")
    ?? throw new Exception("Missing ComplianceConnection string");

builder.Services.AddDbContext<ComplianceDbContext>(options =>
    options.UseSqlServer(complianceConn));

// JWT configuration
var key = Encoding.ASCII.GetBytes(builder.Configuration["Jwt:Key"] ?? "supersecurefallbackkey_that_is_long_enough_123456");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.RequireHttpsMetadata = false;
        options.SaveToken = true;

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(key),
            ValidateIssuer = false,
            ValidateAudience = false,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero,

            // map claim types to token's 'sub' and 'role'
            NameClaimType = JwtRegisteredClaimNames.Sub,
            RoleClaimType = "role"
        };

        // Logging events
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                Console.WriteLine("ComplianceService Jwt OnMessageReceived");
                Console.WriteLine("Authorization: " + context.Request.Headers["Authorization"]);
                return Task.CompletedTask;
            },
            OnTokenValidated = context =>
            {
                Console.WriteLine("ComplianceService Jwt OnTokenValidated");
                // show principal claims for debugging
                foreach (var c in context.Principal.Claims)
                {
                    Console.WriteLine($"Claim: {c.Type} = {c.Value}");
                }
                return Task.CompletedTask;
            },
            OnAuthenticationFailed = context =>
            {
                Console.WriteLine("ComplianceService Jwt OnAuthenticationFailed: " + context.Exception?.Message);
                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization();

// Repo + UoW injection
builder.Services.AddScoped(typeof(IRepository<>), typeof(EfRepository<>));
builder.Services.AddScoped<IUnitOfWork>(sp =>
    new UnitOfWork(sp.GetRequiredService<ComplianceDbContext>()));
builder.Services.AddScoped<IRepositoryWrapper, RepositoryWrapper>();

// MassTransit / RabbitMQ configuration
var rabbitHost = builder.Configuration["RabbitMq:Host"] ?? "localhost";
var rabbitUser = builder.Configuration["RabbitMq:Username"] ?? "guest";
var rabbitPass = builder.Configuration["RabbitMq:Password"] ?? "guest";

builder.Services.AddMassTransit(x =>
{
    x.AddConsumer<ComplianceService.Consumers.SoftwareInstalledConsumer>();

    x.UsingRabbitMq((context, cfg) =>
    {
        cfg.Host(rabbitHost, h =>
        {
            h.Username(rabbitUser);
            h.Password(rabbitPass);
        });

        cfg.ReceiveEndpoint("compliance-software-installed-queue", e =>
        {
            e.ConfigureConsumer<ComplianceService.Consumers.SoftwareInstalledConsumer>(context);
        });
    });
});

var app = builder.Build();

// Swagger in development
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.RoutePrefix = string.Empty;
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "ComplianceService API v1");
    });
}

// Auto-migrate + seed
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ComplianceDbContext>();
    db.Database.Migrate();

    if (!db.ComplianceEvents.Any())
    {
        db.ComplianceEvents.Add(new ComplianceService.Models.ComplianceEvent
        {
            EventId = Guid.NewGuid(),
            LicenseId = Guid.Empty,
            Type = "sample",
            Severity = "low",
            DetectedAt = DateTime.UtcNow,
            Details = "Seeded event",
            Resolved = false
        });
        db.SaveChanges();
    }
}

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
