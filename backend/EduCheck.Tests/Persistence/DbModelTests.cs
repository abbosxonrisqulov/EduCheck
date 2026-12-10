using EduCheck.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EduCheck.Tests.Persistence;

/// <summary>EF Core modeli va migratsiyalar bir-biriga mosligini bazaga ulanmasdan tekshiradi.</summary>
public sealed class DbModelTests
{
    private static ApplicationDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql("Host=localhost;Database=model_only", npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history"))
            .UseSnakeCaseNamingConvention()
            .Options);

    [Fact]
    public void Model_HasNoChangesMissingFromMigrations()
    {
        using var db = CreateContext();

        // Agar bu test yiqilsa: entity o'zgargan, lekin yangi migratsiya qo'shilmagan.
        Assert.False(db.Database.HasPendingModelChanges(),
            "Model o'zgargan. Yangi migratsiya qo'shing: dotnet ef migrations add <Nom> -p EduCheck.Infrastructure -s EduCheck.API -o Persistence/Migrations");
    }

    [Fact]
    public void Model_ContainsAllPlannedTables()
    {
        using var db = CreateContext();
        var tables = db.Model.GetEntityTypes().Select(t => t.GetTableName()).ToHashSet();

        string[] expected =
        [
            "roles", "users", "groups", "group_members", "subjects", "enrollments", "assignments",
            "assignment_groups", "test_cases", "submissions", "execution_jobs", "execution_results",
            "grades", "ai_feedback", "notifications", "refresh_tokens", "activity_logs",
            "calendar_events"
        ];

        foreach (var table in expected)
        {
            Assert.Contains(table, tables);
        }
    }
}
