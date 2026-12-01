using EduCheck.Application.Interfaces;
using Microsoft.OpenApi;

namespace EduCheck.API.Extensions;

public static class ServiceCollectionExtensions
{
    public const string FrontendCorsPolicy = "Frontend";

    public static IServiceCollection AddApiServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddControllers();
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "EduCheck API",
                Version = "v1",
                Description = "Informatika uy vazifalarini avtomatik tekshirish platformasi API"
            });
        });

        var origins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
        services.AddCors(options => options.AddPolicy(FrontendCorsPolicy, policy =>
            policy.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod()));

        services.AddSingleton<IAppEnvironment, AspNetAppEnvironment>();
        return services;
    }

    private sealed class AspNetAppEnvironment(IHostEnvironment env) : IAppEnvironment
    {
        public string EnvironmentName => env.EnvironmentName;
    }
}
