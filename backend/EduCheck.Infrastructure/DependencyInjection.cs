using EduCheck.Infrastructure.HealthChecks;
using EduCheck.Infrastructure.Persistence;
using EduCheck.Infrastructure.Persistence.Interceptors;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EduCheck.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var postgres = configuration.GetConnectionString("Postgres");
        if (string.IsNullOrWhiteSpace(postgres))
        {
            throw new InvalidOperationException(
                "ConnectionStrings:Postgres sozlanmagan. Production'da uni ConnectionStrings__Postgres muhit o'zgaruvchisi orqali bering.");
        }

        var redis = configuration.GetConnectionString("Redis");
        if (string.IsNullOrWhiteSpace(redis))
        {
            throw new InvalidOperationException(
                "ConnectionStrings:Redis sozlanmagan. Production'da uni ConnectionStrings__Redis muhit o'zgaruvchisi orqali bering.");
        }

        services.Configure<DatabaseOptions>(configuration.GetSection(DatabaseOptions.SectionName));

        services.AddSingleton<AuditableEntityInterceptor>();
        services.AddDbContext<ApplicationDbContext>((sp, options) => options
            .UseNpgsql(postgres, npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history"))
            .UseSnakeCaseNamingConvention()
            .AddInterceptors(sp.GetRequiredService<AuditableEntityInterceptor>()));

        services.AddHealthChecks()
            .AddCheck("postgres", new PostgresHealthCheck(postgres), tags: ["ready"])
            .AddRedis(redis, "redis", tags: ["ready"]);

        return services;
    }
}
