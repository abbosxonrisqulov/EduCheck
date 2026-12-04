using EduCheck.Application.Grading;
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
        services.AddScoped<ISubjectService, SubjectService>();
        services.AddScoped<IGroupService, GroupService>();
        services.AddScoped<IAssignmentService, AssignmentService>();
        services.AddScoped<ISubmissionService, SubmissionService>();
        services.AddScoped<IGradingService, GradingService>();
        services.AddScoped<IGradingNotifier, NotificationGradingNotifier>();
        services.AddSingleton(TimeProvider.System);
        return services;
    }
}
