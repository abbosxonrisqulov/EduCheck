using EduCheck.Application.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EduCheck.Infrastructure.BackgroundJobs;

public sealed class ReminderWorkerOptions
{
    public const string SectionName = "Reminders";

    public bool Enabled { get; set; } = true;
    public int IntervalMinutes { get; set; } = 15;
}

/// <summary>Davriy fon vazifasi: muddati yaqinlashgan topshiriqlar va kalendar hodisalari bo'yicha eslatma yuboradi.</summary>
public sealed class ReminderWorker(
    IServiceScopeFactory scopes,
    IOptions<ReminderWorkerOptions> options,
    ILogger<ReminderWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = options.Value;
        if (!settings.Enabled)
        {
            logger.LogInformation("Muddat eslatmalari o'chiq (Reminders:Enabled=false).");
            return;
        }

        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(Math.Max(1, settings.IntervalMinutes)));
        do
        {
            try
            {
                using var scope = scopes.CreateScope();
                var sent = await scope.ServiceProvider.GetRequiredService<IDeadlineReminderService>().SendDueRemindersAsync(stoppingToken);
                if (sent > 0)
                {
                    logger.LogInformation("{Count} ta muddat eslatmasi yuborildi.", sent);
                }

                var events = await scope.ServiceProvider.GetRequiredService<ICalendarService>().SendEventRemindersAsync(stoppingToken);
                if (events > 0)
                {
                    logger.LogInformation("{Count} ta kalendar eslatmasi yuborildi.", events);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Muddat eslatmalarini yuborishda xato");
            }
        }
        while (await WaitAsync(timer, stoppingToken));
    }

    private static async Task<bool> WaitAsync(PeriodicTimer timer, CancellationToken ct)
    {
        try
        {
            return await timer.WaitForNextTickAsync(ct);
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }
}
