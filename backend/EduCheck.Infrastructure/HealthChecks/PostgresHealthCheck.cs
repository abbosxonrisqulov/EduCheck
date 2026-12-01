using Microsoft.Extensions.Diagnostics.HealthChecks;
using Npgsql;

namespace EduCheck.Infrastructure.HealthChecks;

/// <summary>
/// PostgreSQL'ga haqiqiy ulanish ochib "SELECT 1" bajaradi.
/// Xato bo'lsa, uning sababini (masalan, noto'g'ri parol yoki baza yo'qligi) qaytaradi.
/// </summary>
public sealed class PostgresHealthCheck(string connectionString) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = new NpgsqlCommand("SELECT 1", connection);
            await command.ExecuteScalarAsync(cancellationToken);

            return HealthCheckResult.Healthy($"{connection.Host}:{connection.Port}/{connection.Database}");
        }
        catch (Exception ex)
        {
            var target = new NpgsqlConnectionStringBuilder(connectionString);
            return new HealthCheckResult(
                context.Registration.FailureStatus,
                $"PostgreSQL'ga ulanib bo'lmadi ({target.Host}:{target.Port}/{target.Database}, user={target.Username}): {ex.Message}",
                ex);
        }
    }
}
