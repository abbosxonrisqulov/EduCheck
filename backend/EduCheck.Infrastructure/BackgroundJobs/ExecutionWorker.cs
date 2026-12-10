using EduCheck.Application.Grading;
using EduCheck.Application.Interfaces.Persistence;
using EduCheck.Infrastructure.ExternalServices.Judge0;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EduCheck.Infrastructure.BackgroundJobs;

/// <summary>
/// Fon ishlovchisi: execution_jobs navbatidan vazifalarni olib, <see cref="IGradingService"/> orqali tekshiradi.
/// Bir nechta parallel "slot" ishlaydi; vazifani olish atomik (SKIP LOCKED), shuning uchun API'ning bir nechta
/// nusxasi ham xavfsiz ishlaydi.
/// </summary>
public sealed class ExecutionWorker(
    IServiceScopeFactory scopes,
    IOptions<ExecutionWorkerOptions> options,
    IOptions<Judge0Options> judge0,
    TimeProvider time,
    ILogger<ExecutionWorker> logger) : BackgroundService
{
    private long _pausedUntilTicks;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = options.Value;
        if (!settings.WorkerEnabled)
        {
            logger.LogInformation("Kod tekshirish ishlovchisi o'chirilgan (Execution:WorkerEnabled=false).");
            return;
        }

        if (settings.UsesDocker)
        {
            logger.LogWarning("Kod Docker sandbox'ida bajariladi (Execution:Provider=Docker). Bu development uchun: production'da Judge0 ishlating.");
        }
        else if (!judge0.Value.IsConfigured)
        {
            logger.LogWarning("Judge0:BaseUrl sozlanmagan: urinishlar navbatda qoladi va avtomatik tekshirilmaydi.");
            return;
        }

        await RequeueStaleAsync(settings, stoppingToken);
        logger.LogInformation("Kod tekshirish ishlovchisi ishga tushdi ({Concurrency} ta parallel).", settings.Concurrency);

        var slots = Enumerable.Range(0, Math.Max(1, settings.Concurrency)).Select(_ => RunSlotAsync(settings, stoppingToken));
        await Task.WhenAll(slots);
    }

    private async Task RunSlotAsync(ExecutionWorkerOptions settings, CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                // Judge0 ishlamayotgan bo'lsa, barcha slotlar birga kutadi (servisni bombardimon qilmaslik uchun).
                var pause = new DateTime(Interlocked.Read(ref _pausedUntilTicks), DateTimeKind.Utc) - time.GetUtcNow().UtcDateTime;
                if (pause > TimeSpan.Zero)
                {
                    await Task.Delay(pause, ct);
                    continue;
                }

                switch (await ProcessNextAsync(ct))
                {
                    case null:
                        await Task.Delay(settings.PollIntervalMs, ct);
                        break;
                    case GradingOutcome.WillRetry:
                        logger.LogWarning("Kod bajaruvchi (Judge0/Docker) javob bermadi, {Seconds} soniyadan so'ng qayta urinamiz.", settings.RetryDelaySeconds);
                        Interlocked.Exchange(ref _pausedUntilTicks,
                            time.GetUtcNow().UtcDateTime.AddSeconds(settings.RetryDelaySeconds).Ticks);
                        break;
                }
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                // Bitta vazifadagi kutilmagan xato ishlovchini to'xtatmasligi kerak.
                logger.LogError(ex, "Vazifani tekshirishda kutilmagan xato");
                await Task.Delay(settings.PollIntervalMs * 5, ct);
            }
        }
    }

    /// <summary>Bitta vazifani oladi va tekshiradi. Navbat bo'sh bo'lsa null.</summary>
    public async Task<GradingOutcome?> ProcessNextAsync(CancellationToken ct)
    {
        using var scope = scopes.CreateScope();
        var jobs = scope.ServiceProvider.GetRequiredService<IExecutionJobRepository>();
        var jobId = await jobs.ClaimNextAsync(time.GetUtcNow().UtcDateTime, ct);
        if (jobId is null)
        {
            return null;
        }

        logger.LogInformation("Urinish tekshirilmoqda: vazifa {JobId}", jobId);
        return await scope.ServiceProvider.GetRequiredService<IGradingService>().ProcessAsync(jobId.Value, ct);
    }

    private async Task RequeueStaleAsync(ExecutionWorkerOptions settings, CancellationToken ct)
    {
        using var scope = scopes.CreateScope();
        var jobs = scope.ServiceProvider.GetRequiredService<IExecutionJobRepository>();
        var count = await jobs.RequeueStaleAsync(time.GetUtcNow().UtcDateTime.AddMinutes(-settings.StaleAfterMinutes), ct);
        if (count > 0)
        {
            logger.LogWarning("{Count} ta to'xtab qolgan vazifa navbatga qaytarildi.", count);
        }
    }
}
