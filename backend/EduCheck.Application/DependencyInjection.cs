using EduCheck.Application.Ai;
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
        services.AddScoped<IAiFeedbackService, AiFeedbackService>();
        services.AddScoped<IAiFeedbackProcessor, AiFeedbackProcessor>();
        services.AddScoped<IDeadlineReminderService, DeadlineReminderService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IStatisticsService, StatisticsService>();
        services.AddScoped<IAuditService, AuditService>();
        services.AddScoped<IAnalyticsService, AnalyticsService>();
        services.AddScoped<ISimilarityService, SimilarityService>();
        services.AddScoped<IGamificationService, GamificationService>();
        services.AddScoped<ICalendarService, CalendarService>();
        services.AddSingleton(TimeProvider.System);
        return services;
    }
}
