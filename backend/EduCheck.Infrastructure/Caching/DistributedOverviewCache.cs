using System.Text.Json;
using EduCheck.Application.DTOs.Statistics;
using EduCheck.Application.Services;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;

namespace EduCheck.Infrastructure.Caching;

/// <summary>Umumiy statistika Redis'da 60 soniya saqlanadi. Redis ishlamasa, xato yutiladi va hisob bazadan olinadi.</summary>
public sealed class DistributedOverviewCache(IDistributedCache cache, ILogger<DistributedOverviewCache> logger) : IOverviewCache
{
    private const string Key = "educheck:stats:overview:v1";
    private static readonly DistributedCacheEntryOptions Entry = new() { AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(60) };

    public async Task<OverviewDto> GetOrCreateAsync(Func<CancellationToken, Task<OverviewDto>> factory, CancellationToken ct = default)
    {
        try
        {
            var cached = await cache.GetStringAsync(Key, ct);
            if (cached is not null && JsonSerializer.Deserialize<OverviewDto>(cached) is { } hit)
            {
                return hit;
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Statistika keshidan o'qib bo'lmadi, bazadan hisoblanadi.");
        }

        var value = await factory(ct);
        try
        {
            await cache.SetStringAsync(Key, JsonSerializer.Serialize(value), Entry, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Statistika keshiga yozib bo'lmadi.");
        }

        return value;
    }
}
