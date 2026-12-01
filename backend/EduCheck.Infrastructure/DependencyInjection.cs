using EduCheck.Infrastructure.HealthChecks;
using EduCheck.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EduCheck.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var postgres = configuration.GetConnectionString("Postgres")
            ?? throw new InvalidOperationException("ConnectionStrings:Postgres sozlanmagan.");
        var redis = configuration.GetConnectionString("Redis")
            ?? throw new InvalidOperationException("ConnectionStrings:Redis sozlanmagan.");

        services.AddDbContext<ApplicationDbContext>(options => options.UseNpgsql(postgres));

        services.AddHealthChecks()
            .AddCheck("postgres", new PostgresHealthCheck(postgres), tags: ["ready"])
            .AddRedis(redis, "redis", tags: ["ready"]);

        return services;
    }
}
