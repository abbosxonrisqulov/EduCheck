using EduCheck.Application.Interfaces;
using EduCheck.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace EduCheck.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IHealthService, HealthService>();
        return services;
    }
}
