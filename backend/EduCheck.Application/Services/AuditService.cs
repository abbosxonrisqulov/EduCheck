using EduCheck.Application.DTOs.Audit;
using EduCheck.Application.DTOs.Users;
using EduCheck.Application.Interfaces.Persistence;

namespace EduCheck.Application.Services;

public interface IAuditService
{
    Task<PagedResult<AuditLogDto>> ListAsync(AuditLogFilter filter, int page, int pageSize, CancellationToken ct = default);
}

/// <summary>Audit jurnalini ko'rish (faqat administrator). Jurnal o'zgartirilmaydi va o'chirilmaydi.</summary>
public sealed class AuditService(IActivityLogRepository logs) : IAuditService
{
    public const int MaxPageSize = 200;

    public async Task<PagedResult<AuditLogDto>> ListAsync(AuditLogFilter filter, int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);
        filter = filter with { Action = string.IsNullOrWhiteSpace(filter.Action) ? null : filter.Action.Trim().ToLowerInvariant() };
        var items = await logs.ListAsync(filter, (page - 1) * pageSize, pageSize, ct);
        return new PagedResult<AuditLogDto>(items, await logs.CountAsync(filter, ct), page, pageSize);
    }
}
