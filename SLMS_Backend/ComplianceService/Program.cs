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
using Microsoft.AspNetCore.Authentication;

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

// ---------------------------
// JWT configuration (robust)
// ---------------------------
// Try both config keys (JWT and Jwt) for compatibility with different services
var jwtKey = builder.Configuration["JWT:Key"]
             ?? builder.Configuration["Jwt:Key"]
             ?? builder.Configuration["JWT:Key"]  // redundant but defensive
             ?? throw new Exception("Missing JWT:Key or Jwt:Key in configuration");

// Convert to bytes (prefer UTF8)
var keyBytes = Encoding.UTF8.GetBytes(jwtKey);

// Configure authentication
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

        // If you do want issuer/audience validation, set them in ALL services and enable here
        ValidateIssuer = false,
        ValidateAudience = false,

        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero,

        // Important: use Name claim that your Auth service emits
        NameClaimType = ClaimTypes.Name,

        // Important: Auth service emits "role" (and sometimes ClaimTypes.Role). Use "role" so ASP.NET core role checks work.
        RoleClaimType = "role"
    };

    // Helpful logging for debug - keeps behavior visible in console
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

// Optional: normalize role claims so libraries that expect ClaimTypes.Role still work
builder.Services.AddScoped<IClaimsTransformation, NormalizeRoleClaimsTransformation>();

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

// Ensure authentication middleware is added before authorization and controllers
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

// ---------------------------
// Claims transformer class
// ---------------------------
public class NormalizeRoleClaimsTransformation : IClaimsTransformation
{
    // Add/duplicate role claims as ClaimTypes.Role if only "role" exists, and ensure Name is present.
    public Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal)
    {
        if (principal == null) return Task.FromResult(principal);
        if (!principal.Identity?.IsAuthenticated ?? true) return Task.FromResult(principal);

        var identity = principal.Identity as ClaimsIdentity;
        if (identity == null) return Task.FromResult(principal);

        // If there's a "role" claim but no ClaimTypes.Role, add duplicates so both work.
        var hasNamedRole = principal.Claims.Any(c => c.Type == ClaimTypes.Role);
        var hasJwtRole = principal.Claims.Any(c => c.Type == "role");

        if (!hasNamedRole && hasJwtRole)
        {
            var roleClaims = principal.Claims.Where(c => c.Type == "role").ToList();
            foreach (var rc in roleClaims)
            {
                identity.AddClaim(new Claim(ClaimTypes.Role, rc.Value));
            }
        }

        // If there's sub but not Name, map it
        var hasName = principal.Claims.Any(c => c.Type == ClaimTypes.Name);
        var hasSub = principal.Claims.Any(c => c.Type == JwtRegisteredClaimNames.Sub);
        if (!hasName && hasSub)
        {
            var sub = principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
            if (!string.IsNullOrEmpty(sub))
            {
                identity.AddClaim(new Claim(ClaimTypes.Name, sub));
            }
        }

        return Task.FromResult(principal);
    }
}
