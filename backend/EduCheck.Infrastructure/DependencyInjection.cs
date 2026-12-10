using EduCheck.Application.Ai;
using EduCheck.Application.Interfaces.Ai;
using EduCheck.Application.Interfaces.Auth;
using EduCheck.Application.Interfaces.Reports;
using EduCheck.Application.Services;
using EduCheck.Application.Interfaces.Persistence;
using EduCheck.Application.Interfaces.Execution;
using EduCheck.Infrastructure.BackgroundJobs;
using EduCheck.Infrastructure.Caching;
using EduCheck.Infrastructure.Reports;
using EduCheck.Infrastructure.ExternalServices.Ai;
using EduCheck.Infrastructure.ExternalServices.Docker;
using EduCheck.Infrastructure.ExternalServices.Judge0;
using EduCheck.Infrastructure.HealthChecks;
using EduCheck.Infrastructure.Identity;
using EduCheck.Infrastructure.Persistence;
using EduCheck.Infrastructure.Persistence.Interceptors;
using EduCheck.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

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
        services.Configure<SeedOptions>(configuration.GetSection(SeedOptions.SectionName));

        services.AddSingleton<AuditableEntityInterceptor>();
        services.AddDbContext<ApplicationDbContext>((sp, options) => options
            .UseNpgsql(postgres, npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history"))
            .UseSnakeCaseNamingConvention()
            .AddInterceptors(sp.GetRequiredService<AuditableEntityInterceptor>()));

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<IActivityLogRepository, ActivityLogRepository>();
        services.AddScoped<ISubjectRepository, SubjectRepository>();
        services.AddScoped<IGroupRepository, GroupRepository>();
        services.AddScoped<IAssignmentRepository, AssignmentRepository>();
        services.AddScoped<ISubmissionRepository, SubmissionRepository>();
        services.AddScoped<IExecutionJobRepository, ExecutionJobRepository>();
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<IAiFeedbackRepository, AiFeedbackRepository>();
        services.AddScoped<IStatisticsRepository, StatisticsRepository>();
        services.AddScoped<ICalendarRepository, CalendarRepository>();

        // Redis: qisqa muddatli kesh (umumiy statistika).
        services.AddStackExchangeRedisCache(options =>
        {
            options.Configuration = redis;
            options.InstanceName = "educheck:";
        });
        services.AddSingleton<IOverviewCache, DistributedOverviewCache>();
        services.AddSingleton<IReportExporter, ReportExporter>();

        // Kod bajarish: Execution:Provider = Judge0 (sozlangan bo'lsa) yoki Docker (development), va fon ishlovchisi.
        var executionSection = configuration.GetSection(ExecutionWorkerOptions.SectionName);
        services.Configure<ExecutionWorkerOptions>(executionSection);
        services.Configure<DockerExecutorOptions>(configuration.GetSection(DockerExecutorOptions.SectionName));
        var judge0Section = configuration.GetSection(Judge0Options.SectionName);
        services.Configure<Judge0Options>(judge0Section);
        if (executionSection.Get<ExecutionWorkerOptions>() is { UsesDocker: true })
        {
            services.AddSingleton<ICodeExecutor, DockerCodeExecutor>();
        }
        else if (judge0Section.Get<Judge0Options>() is { IsConfigured: true } judge0)
        {
            services.AddHttpClient<ICodeExecutor, Judge0CodeExecutor>(client =>
            {
                client.BaseAddress = new Uri(judge0.BaseUrl.TrimEnd('/') + "/");
                client.Timeout = TimeSpan.FromSeconds(judge0.RequestTimeoutSeconds);
                if (!string.IsNullOrWhiteSpace(judge0.AuthToken))
                {
                    client.DefaultRequestHeaders.Add("X-Auth-Token", judge0.AuthToken);
                }
            });
        }
        else
        {
            services.AddSingleton<ICodeExecutor, DisabledCodeExecutor>();
        }

        services.AddHostedService<ExecutionWorker>();

        // AI yordamchi: provayder sozlanmagan bo'lsa o'chiq adapter.
        var aiSection = configuration.GetSection(AiProviderOptions.SectionName);
        services.Configure<AiProviderOptions>(aiSection);
        services.Configure<AiFeedbackOptions>(aiSection);
        services.Configure<AiWorkerOptions>(configuration.GetSection(AiWorkerOptions.SectionName));
        if (aiSection.Get<AiProviderOptions>() is { IsConfigured: true } ai)
        {
            services.AddHttpClient<IAiAssistant, OpenAiCompatibleAssistant>(client =>
            {
                client.BaseAddress = new Uri(ai.EffectiveBaseUrl.TrimEnd('/') + "/");
                client.Timeout = TimeSpan.FromSeconds(ai.TimeoutSeconds);
            });
        }
        else
        {
            services.AddSingleton<IAiAssistant, DisabledAiAssistant>();
        }

        services.AddHostedService<AiFeedbackWorker>();

        services.Configure<ReminderWorkerOptions>(configuration.GetSection(ReminderWorkerOptions.SectionName));
        services.AddHostedService<ReminderWorker>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<JwtOptions>, JwtOptionsValidator>();
        services.AddSingleton<ITokenService, JwtTokenService>();
        services.AddSingleton<IPasswordHasher, PasswordHasher>();

        services.AddHealthChecks()
            .AddCheck("postgres", new PostgresHealthCheck(postgres), tags: ["ready"])
            .AddRedis(redis, "redis", tags: ["ready"]);

        return services;
    }
}
