using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Api.Auth;
using Api.Common;
using Api.Middleware;
using Application;
using Infrastructure;
using Infrastructure.Persistence;
using Infrastructure.Persistence.Seed;
using Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Serilog;

// ---------------------------------------------------------------------------
// PHASE 1 - BUILD: register every service the app will need in the DI container.
// Nothing runs yet; this is pure configuration.
// ---------------------------------------------------------------------------
var builder = WebApplication.CreateBuilder(args);

// Structured logging: settings come from appsettings.json, and output goes to both
// the console and a daily-rolling file under logs/.
builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.File("logs/api-.log", rollingInterval: RollingInterval.Day));

// The two layer-level registration helpers. Each layer owns the knowledge of its own
// wiring, so this file never mentions a concrete service or DbContext type.
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// Lets CurrentUserAccessor reach the current request in order to read JWT claims.
// It is the only component allowed to touch HttpContext.
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserAccessor, CurrentUserAccessor>();

// Registering the filter globally means every controller action gets FluentValidation
// automatically — no [ValidateModel] attribute to remember on each one.
builder.Services.AddControllers(options => options.Filters.Add<ValidationFilter>());

// The API validates requests explicitly through FluentValidation, so the default
// model-state 400 is turned off in favour of the shared 422 envelope.
builder.Services.Configure<Microsoft.AspNetCore.Mvc.ApiBehaviorOptions>(options =>
    options.SuppressModelStateInvalidFilter = true);

// Fail fast at start-up rather than at the first login attempt if the signing key,
// issuer or audience is missing.
var jwt = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>()
    ?? throw new InvalidOperationException("JWT configuration is missing.");

// By default .NET rewrites JWT claim names into long legacy URIs. Turning that off
// keeps the claims exactly as JwtTokenService wrote them, so both sides agree.
JwtSecurityTokenHandler.DefaultMapInboundClaims = false;
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        // How every incoming token is checked. If any of these fail the request never
        // reaches a controller — it is rejected with 401 by the middleware.
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            // Rejects expired tokens.
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            // The shared secret. Same key signs and verifies, which is why it must never
            // leave the server.
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
            // Tells ASP.NET which claim to read for [Authorize(Roles = "...")] and which one
            // identifies the user.
            RoleClaimType = ClaimTypes.Role,
            NameClaimType = JwtRegisteredClaimNames.Sub,
            // Default is 5 minutes of leeway for clock differences; tightened to 1 so expiry
            // is close to exact.
            ClockSkew = TimeSpan.FromMinutes(1)
        };
    });
builder.Services.AddAuthorization();

// CORS: browsers block cross-origin calls unless the API says otherwise. The Next.js
// frontend runs on a different port, so its origin is allowlisted here.
var corsPolicy = "frontend";
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? new[] { "http://localhost:3000" };
builder.Services.AddCors(options => options.AddPolicy(corsPolicy, policy => policy
    .WithOrigins(allowedOrigins)
    .AllowAnyHeader()
    .AllowAnyMethod()));

builder.Services.AddEndpointsApiExplorer();
// Swagger/OpenAPI: generates interactive API docs at /swagger in development.
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Assignment & Submission Management API",
        Version = "v1",
        Description = "Role-based API for managing assignments and student submissions."
    });

    // Adds the "Authorize" button to the Swagger UI so protected endpoints can be
    // tried out with a real token.
    var scheme = new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Paste the JWT returned by /api/auth/login. Do not prefix it with 'Bearer'.",
        Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
    };
    options.AddSecurityDefinition("Bearer", scheme);
    options.AddSecurityRequirement(new OpenApiSecurityRequirement { [scheme] = Array.Empty<string>() });
});

// ---------------------------------------------------------------------------
// PHASE 2 - RUN: build the app and assemble the middleware pipeline.
//
// ORDER MATTERS. Each request passes through these in the order written, and the
// response passes back out in reverse.
// ---------------------------------------------------------------------------
var app = builder.Build();

// First in the pipeline, so it wraps everything after it and can catch any
// exception thrown further down and turn it into a clean JSON error.
app.UseMiddleware<ExceptionHandlingMiddleware>();

// Live API docs. On by default in development, but switchable so a deployed
// environment can expose them deliberately rather than by accident.
if (app.Configuration.GetValue("Swagger:Enabled", app.Environment.IsDevelopment()))
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Schema and demo data. Both default to on in development so a fresh clone comes up
// working, and off elsewhere - a production deployment should apply migrations as a
// deliberate step, and must never have demo accounts created underneath it.
var autoMigrate = app.Configuration.GetValue("Database:AutoMigrate", app.Environment.IsDevelopment());
var seedDemoData = app.Configuration.GetValue("Database:SeedDemoData", app.Environment.IsDevelopment());
if (autoMigrate || seedDemoData)
{
    await MigrateAndSeedAsync(app, autoMigrate, seedDemoData);
}

// One tidy log line per request instead of the framework default.
app.UseSerilogRequestLogging();
app.UseCors(corsPolicy);
// Authentication first (who are you? - reads and verifies the JWT), then
// authorization (are you allowed? - applies the [Authorize] rules). Swapping
// these two lines would make every authorization check see an anonymous user.
app.UseAuthentication();
app.UseAuthorization();
// Routes the request to the matching controller action.
app.MapControllers();
// Unauthenticated liveness probe for Docker and load balancers.
app.MapGet("/health", () => Results.Ok(new { status = "healthy" })).AllowAnonymous();

// Starts listening. Blocks here until the process is shut down.
app.Run();

/// <summary>
/// Applies any pending EF migrations and then inserts the demo data, either step
/// independently switchable via configuration.
///
/// Uses its own DI scope because the services involved are scoped (normally
/// per-request) and there is no request at start-up.
/// </summary>
static async Task MigrateAndSeedAsync(WebApplication app, bool migrate, bool seed)
{
    using var scope = app.Services.CreateScope();
    if (migrate)
    {
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();
    }
    if (seed)
    {
        var seeder = scope.ServiceProvider.GetRequiredService<DatabaseSeeder>();
        await seeder.SeedAsync();
    }
}

// Exposed so the WebApplicationFactory-based integration surface can reference the entry point.
public partial class Program;
