using EduCheck.Application.Interfaces.Auth;
using EduCheck.Application.Services;
using EduCheck.Domain.Entities;
using EduCheck.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EduCheck.Infrastructure.Persistence;

public static class DatabaseInitializer
{
    /// <summary>
    /// Sozlamaga ko'ra migratsiyalarni qo'llaydi va boshlang'ich administratorni yaratadi.
    /// Baza ishlamasa ilova baribir ishga tushadi: sabab logda va /api/v1/health/ready da ko'rinadi.
    /// </summary>
    public static async Task InitializeDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        using var scope = services.CreateScope();
        var provider = scope.ServiceProvider;
        var logger = provider.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(DatabaseInitializer));
        var db = provider.GetRequiredService<ApplicationDbContext>();

        try
        {
            if (provider.GetRequiredService<IOptions<DatabaseOptions>>().Value.ApplyMigrationsOnStartup)
            {
                var pending = (await db.Database.GetPendingMigrationsAsync(cancellationToken)).ToList();
                if (pending.Count > 0)
                {
                    logger.LogInformation("Migratsiyalar qo'llanmoqda: {Migrations}", string.Join(", ", pending));
                    await db.Database.MigrateAsync(cancellationToken);
                }
            }

            await SeedAdminAsync(db, provider, logger, cancellationToken);
            await SeedDemoAsync(db, provider, logger, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex,
                "Bazani tayyorlab bo'lmadi (migratsiya yoki seed). PostgreSQL ishlayotganini tekshiring: docker compose ps");
        }
    }

    private static async Task SeedDemoAsync(
        ApplicationDbContext db, IServiceProvider provider, ILogger logger, CancellationToken ct)
    {
        var seed = provider.GetRequiredService<IOptions<SeedOptions>>().Value;
        if (!seed.Demo)
        {
            return;
        }

        if (!provider.GetRequiredService<IHostEnvironment>().IsDevelopment())
        {
            logger.LogWarning("Seed:Demo faqat Development muhitida ishlaydi, demo ma'lumotlar yaratilmadi.");
            return;
        }

        await DemoDataSeeder.SeedAsync(db, provider.GetRequiredService<IPasswordHasher>(), seed, logger, ct);
    }

    private static async Task SeedAdminAsync(
        ApplicationDbContext db, IServiceProvider provider, ILogger logger, CancellationToken ct)
    {
        var seed = provider.GetRequiredService<IOptions<SeedOptions>>().Value;
        if (string.IsNullOrWhiteSpace(seed.AdminEmail))
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(seed.AdminPassword))
        {
            logger.LogWarning(
                "Seed:AdminPassword berilmagan, administrator yaratilmadi. Development uchun: cd backend/EduCheck.API; " +
                "dotnet user-secrets set \"Seed:AdminPassword\" \"<parol>\"");
            return;
        }

        var normalizedEmail = AuthService.NormalizeEmail(seed.AdminEmail);
        if (await db.Users.AnyAsync(u => u.NormalizedEmail == normalizedEmail, ct))
        {
            return;
        }

        var hasher = provider.GetRequiredService<IPasswordHasher>();
        db.Users.Add(new User
        {
            Email = seed.AdminEmail.Trim(),
            NormalizedEmail = normalizedEmail,
            PasswordHash = hasher.Hash(seed.AdminPassword),
            FirstName = seed.AdminFirstName,
            LastName = seed.AdminLastName,
            RoleId = UserRole.Admin
        });
        await db.SaveChangesAsync(ct);
        logger.LogInformation("Boshlang'ich administrator yaratildi: {Email}", seed.AdminEmail);
    }
}
