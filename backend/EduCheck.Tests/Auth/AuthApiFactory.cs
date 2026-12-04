using EduCheck.Application.Interfaces.Ai;
using EduCheck.Application.Interfaces.Execution;
using EduCheck.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace EduCheck.Tests.Auth;

/// <summary>
/// Haqiqiy API, lekin PostgreSQL o'rniga xotiradagi (InMemory) baza. Shu sababli testlar Docker'siz ishlaydi.
/// </summary>
public class AuthApiFactory : WebApplicationFactory<Program>
{
    public const string AdminEmail = "admin@test.local";
    public const string AdminPassword = "AdminPass123";

    /// <summary>Testlarda vaqtni oldinga surish uchun (masalan, yuborishlar orasidagi minimal oraliq).</summary>
    public MutableTimeProvider Clock { get; } = new();

    /// <summary>Judge0 o'rniga soxta bajaruvchi (Docker'siz testlar uchun).</summary>
    public FakeCodeExecutor Executor { get; } = new();

    /// <summary>Haqiqiy AI provayder o'rniga soxta yordamchi.</summary>
    public FakeAiAssistant Ai { get; } = new();

    /// <summary>Voris fabrikalar sozlamalarni almashtirishi uchun (masalan, past rate limit).</summary>
    protected virtual IEnumerable<(string Key, string Value)> ExtraSettings => [];

    private readonly string _databaseName = $"educheck-tests-{Guid.NewGuid()}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Postgres", "Host=localhost;Database=unused;Username=test;Password=test");
        builder.UseSetting("ConnectionStrings:Redis", "localhost:6379,abortConnect=false");
        builder.UseSetting("Jwt:SigningKey", "test-signing-key-test-signing-key-0123456789");
        builder.UseSetting("Seed:AdminEmail", AdminEmail);
        builder.UseSetting("Seed:AdminPassword", AdminPassword);
        builder.UseSetting("RateLimiting:AuthPermitPerMinute", "1000");
        builder.UseSetting("RateLimiting:RunPermitPerMinute", "1000");
        builder.UseSetting("Execution:WorkerEnabled", "false");
        builder.UseSetting("AiWorker:WorkerEnabled", "false");
        builder.UseSetting("Reminders:Enabled", "false");
        builder.UseSetting("Ai:MaxRequestsPerSubmission", "2");
        builder.UseSetting("RateLimiting:GlobalPermitPerMinute", "100000");
        foreach (var (key, value) in ExtraSettings)
        {
            builder.UseSetting(key, value);
        }

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<ApplicationDbContext>>();
            services.AddDbContext<ApplicationDbContext>(o => o.UseInMemoryDatabase(_databaseName));
            services.RemoveAll<ICodeExecutor>();
            services.AddSingleton<ICodeExecutor>(Executor);
            services.RemoveAll<IDistributedCache>();
            services.AddDistributedMemoryCache();
            services.RemoveAll<IAiAssistant>();
            services.AddSingleton<IAiAssistant>(Ai);
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Clock);
        });
    }
}

/// <summary>Haqiqiy vaqt + sozlanadigan siljish.</summary>
public sealed class MutableTimeProvider : TimeProvider
{
    public TimeSpan Offset { get; set; }

    public override DateTimeOffset GetUtcNow() => base.GetUtcNow() + Offset;

    public void Advance(TimeSpan by) => Offset += by;
}
