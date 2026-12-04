using EduCheck.Application.DTOs.Notifications;
using EduCheck.Application.Interfaces.Persistence;
using EduCheck.Domain.Entities;
using EduCheck.Domain.Enums;
using EduCheck.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EduCheck.Infrastructure.Repositories;

public sealed class NotificationRepository(ApplicationDbContext db) : INotificationRepository
{
    public void Add(Notification notification) => db.Notifications.Add(notification);

    public async Task<IReadOnlyList<NotificationDto>> ListAsync(Guid userId, bool unreadOnly, int skip, int take, CancellationToken ct = default) =>
        await Query(userId, unreadOnly)
            .OrderByDescending(n => n.CreatedAtUtc).ThenByDescending(n => n.Id)
            .Skip(skip).Take(take)
            .Select(n => new NotificationDto(n.Id, n.Type, n.Title, n.Message, n.Link, n.ReadAtUtc != null, n.CreatedAtUtc))
            .ToListAsync(ct);

    public Task<int> CountAsync(Guid userId, bool unreadOnly, CancellationToken ct = default) =>
        Query(userId, unreadOnly).CountAsync(ct);

    public Task<Notification?> GetOwnedAsync(Guid id, Guid userId, CancellationToken ct = default) =>
        db.Notifications.FirstOrDefaultAsync(n => n.Id == id && n.UserId == userId, ct);

    public async Task<int> MarkAllReadAsync(Guid userId, DateTime nowUtc, CancellationToken ct = default)
    {
        if (db.Database.IsRelational())
        {
            return await db.Notifications
                .Where(n => n.UserId == userId && n.ReadAtUtc == null)
                .ExecuteUpdateAsync(u => u.SetProperty(n => n.ReadAtUtc, nowUtc), ct);
        }

        var unread = await db.Notifications.Where(n => n.UserId == userId && n.ReadAtUtc == null).ToListAsync(ct);
        unread.ForEach(n => n.MarkAsRead(nowUtc));
        await db.SaveChangesAsync(ct);
        return unread.Count;
    }

    private IQueryable<Notification> Query(Guid userId, bool unreadOnly) =>
        db.Notifications.AsNoTracking().Where(n => n.UserId == userId && (!unreadOnly || n.ReadAtUtc == null));

    public async Task<IReadOnlyList<DeadlineReminderCandidate>> ListDeadlineReminderCandidatesAsync(
        DateTime fromUtc, DateTime toUtc, CancellationToken ct = default)
    {
        // Guruh bo'yicha muddat farq qilishi mumkin: avval oynaga tushishi mumkin bo'lganlarni olamiz,
        // keyin talaba uchun eng kech muddatni hisoblab, qayta filtrlaymiz.
        var rows = await (
                from ag in db.AssignmentGroups.AsNoTracking()
                where ag.Assignment!.Status == AssignmentStatus.Published
                from m in ag.Group!.Members
                let due = ag.DueAtUtcOverride ?? ag.Assignment!.DueAtUtc
                where due > fromUtc
                where !db.Submissions.Any(s => s.AssignmentId == ag.AssignmentId && s.StudentId == m.UserId)
                select new { m.UserId, ag.AssignmentId, ag.Assignment!.Title, Due = due })
            .ToListAsync(ct);

        var candidates = rows
            .GroupBy(r => (r.UserId, r.AssignmentId))
            .Select(g => new DeadlineReminderCandidate(g.Key.UserId, g.Key.AssignmentId, g.First().Title, g.Max(r => r.Due)))
            .Where(c => c.DueAtUtc <= toUtc)
            .ToList();
        if (candidates.Count == 0)
        {
            return candidates;
        }

        var userIds = candidates.Select(c => c.StudentId).Distinct().ToList();
        var alreadySent = (await db.Notifications.AsNoTracking()
                .Where(n => n.Type == NotificationType.DeadlineReminder && userIds.Contains(n.UserId) && n.Link != null)
                .Select(n => new { n.UserId, n.Link })
                .ToListAsync(ct))
            .Select(n => (n.UserId, n.Link!))
            .ToHashSet();

        return candidates
            .Where(c => !alreadySent.Contains((c.StudentId, Application.Services.DeadlineReminderService.ReminderLink(c.AssignmentId))))
            .ToList();
    }
}
