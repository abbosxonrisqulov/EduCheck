using EduCheck.Application.Interfaces;
using EduCheck.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace EduCheck.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IHealthService, HealthService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserService, UserService>();
        services.AddSingleton(TimeProvider.System);
        return services;
    }
}
