using EduCheck.Application.DTOs.Audit;
using EduCheck.Application.Interfaces.Persistence;
using EduCheck.Domain.Entities;
using EduCheck.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EduCheck.Infrastructure.Repositories;

public sealed class ActivityLogRepository(ApplicationDbContext db) : IActivityLogRepository
{
    public void Add(ActivityLog log) => db.ActivityLogs.Add(log);

    public async Task<IReadOnlyList<AuditLogDto>> ListAsync(AuditLogFilter filter, int skip, int take, CancellationToken ct = default) =>
        await Query(filter)
            .OrderByDescending(l => l.CreatedAtUtc).ThenByDescending(l => l.Id)
            .Skip(skip).Take(take)
            .Select(l => new AuditLogDto(l.Id, l.CreatedAtUtc, l.UserId, l.User != null ? l.User.Email : null,
                l.Action, l.EntityName, l.EntityId, l.Details, l.IpAddress))
            .ToListAsync(ct);

    public Task<int> CountAsync(AuditLogFilter filter, CancellationToken ct = default) => Query(filter).CountAsync(ct);

    private IQueryable<ActivityLog> Query(AuditLogFilter f)
    {
        var query = db.ActivityLogs.AsNoTracking();
        if (f.UserId is { } userId)
        {
            query = query.Where(l => l.UserId == userId);
        }

        if (!string.IsNullOrWhiteSpace(f.Action))
        {
            query = query.Where(l => l.Action.StartsWith(f.Action));
        }

        if (f.EntityId is { } entityId)
        {
            query = query.Where(l => l.EntityId == entityId);
        }

        if (f.FromUtc is { } from)
        {
            query = query.Where(l => l.CreatedAtUtc >= from);
        }

        if (f.ToUtc is { } to)
        {
            query = query.Where(l => l.CreatedAtUtc <= to);
        }

        return query;
    }
}
