using System.Text.Json.Serialization;
using EduCheck.Application.Interfaces;
using Microsoft.OpenApi;

namespace EduCheck.API.Extensions;

public static class ServiceCollectionExtensions
{
    public const string FrontendCorsPolicy = "Frontend";

    public static IServiceCollection AddApiServices(this IServiceCollection services, IConfiguration configuration)
    {
        // Enumlar JSON'da matn ko'rinishida: "role": "Teacher".
        services.AddControllers()
            .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "EduCheck API",
                Version = "v1",
                Description = "Informatika uy vazifalarini avtomatik tekshirish platformasi API"
            });

            // Swagger'dagi "Authorize" tugmasi: login javobidagi accessToken shu yerga qo'yiladi.
            options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                Description = "POST /api/v1/auth/login javobidagi accessToken qiymatini kiriting (\"Bearer\" so'zisiz)."
            });
            options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference("Bearer", document)] = []
            });

            var xml = Path.Combine(AppContext.BaseDirectory, "EduCheck.API.xml");
            if (File.Exists(xml))
            {
                options.IncludeXmlComments(xml);
            }
        });

        var origins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
        services.AddCors(options => options.AddPolicy(FrontendCorsPolicy, policy =>
            policy.WithOrigins(origins)
                .WithMethods("GET", "POST", "PUT", "DELETE")
                .WithHeaders("Authorization", "Content-Type", "Accept", "Accept-Language")
                .WithExposedHeaders("Content-Disposition", "Retry-After")
                .SetPreflightMaxAge(TimeSpan.FromHours(1))));

        services.AddSingleton<IAppEnvironment, AspNetAppEnvironment>();
        return services;
    }

    private sealed class AspNetAppEnvironment(IHostEnvironment env) : IAppEnvironment
    {
        public string EnvironmentName => env.EnvironmentName;
    }
}
