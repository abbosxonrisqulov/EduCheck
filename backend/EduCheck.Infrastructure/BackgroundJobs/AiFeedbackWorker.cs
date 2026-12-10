using EduCheck.Application.Ai;
using EduCheck.Application.Interfaces.Ai;
using EduCheck.Application.Interfaces.Persistence;
using EduCheck.Infrastructure.ExternalServices.Ai;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EduCheck.Infrastructure.BackgroundJobs;

/// <summary>
/// AI tushuntirish so'rovlari navbatini (ai_feedback, status = Pending) qayta ishlaydi. Navbat PostgreSQL'da,
/// shuning uchun server qayta ishga tushsa ham so'rovlar yo'qolmaydi; SKIP LOCKED bir nechta nusxada xavfsiz.
/// </summary>
public sealed class AiFeedbackWorker(
    IServiceScopeFactory scopes,
    IOptions<AiWorkerOptions> options,
    IAiAssistant assistant,
    TimeProvider time,
    ILogger<AiFeedbackWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = options.Value;
        if (!settings.WorkerEnabled || !assistant.IsEnabled)
        {
            logger.LogInformation("AI ishlovchisi o'chiq (AI sozlanmagan yoki AiWorker:WorkerEnabled=false).");
            return;
        }

        using (var scope = scopes.CreateScope())
        {
            var stale = await scope.ServiceProvider.GetRequiredService<IAiFeedbackRepository>()
                .RequeueStaleAsync(time.GetUtcNow().UtcDateTime.AddMinutes(-settings.StaleAfterMinutes), stoppingToken);
            if (stale > 0)
            {
                logger.LogWarning("{Count} ta to'xtab qolgan AI so'rovi navbatga qaytarildi.", stale);
            }
        }

        logger.LogInformation("AI ishlovchisi ishga tushdi: {Provider} / {Model}.", assistant.ProviderName, assistant.ModelName);
        await Task.WhenAll(Enumerable.Range(0, Math.Max(1, settings.Concurrency)).Select(_ => RunSlotAsync(settings, stoppingToken)));
    }

    private async Task RunSlotAsync(AiWorkerOptions settings, CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                switch (await ProcessNextAsync(ct))
                {
                    case null:
                        await Task.Delay(settings.PollIntervalMs, ct);
                        break;
                    case AiProcessingOutcome.WillRetry:
                        logger.LogWarning("AI provayder javob bermadi, {Seconds} soniyadan so'ng qayta urinamiz.", settings.RetryDelaySeconds);
                        await Task.Delay(TimeSpan.FromSeconds(settings.RetryDelaySeconds), ct);
                        break;
                }
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "AI so'rovini qayta ishlashda kutilmagan xato");
                await Task.Delay(settings.PollIntervalMs * 5, ct);
            }
        }
    }

    public async Task<AiProcessingOutcome?> ProcessNextAsync(CancellationToken ct)
    {
        using var scope = scopes.CreateScope();
        var id = await scope.ServiceProvider.GetRequiredService<IAiFeedbackRepository>().ClaimNextAsync(time.GetUtcNow().UtcDateTime, ct);
        if (id is null)
        {
            return null;
        }

        return await scope.ServiceProvider.GetRequiredService<IAiFeedbackProcessor>().ProcessAsync(id.Value, ct);
    }
}
