using Application.Abstractions;
using Domain.Abstractions;
using Infrastructure.Persistence;
using Infrastructure.Persistence.Seed;
using Infrastructure.Security;
using Infrastructure.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure;

/// <summary>
/// Wires up the Infrastructure layer: the database, the clock, and the two security
/// implementations. This is the file that binds the Application layer's interfaces
/// to real, external-facing implementations.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("Connection string 'Default' is not configured.");

        // The EF Core context, talking to PostgreSQL. Registered as scoped by default:
        // one context (and therefore one unit of work) per HTTP request.
        services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));
        // Expose the same instance under the Application-layer interface, so services
        // depend on IAppDbContext while still sharing the request's change tracker.
        services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());

        // Binds the "Jwt" section of appsettings.json to a strongly typed options object.
        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));

        // Singleton: the clock holds no state, so one instance for the whole process is fine.
        // The two below are scoped simply to match the DbContext lifetime.
        services.AddSingleton<IClock, SystemClock>();
        services.AddScoped<IPasswordHasher, BcryptPasswordHasher>();
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        // Only used at start-up in development (see Program.MigrateAndSeedAsync).
        services.AddScoped<DatabaseSeeder>();

        return services;
    }
}
