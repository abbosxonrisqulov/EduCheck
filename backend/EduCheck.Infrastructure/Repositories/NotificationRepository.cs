using EduCheck.Application.Interfaces.Persistence;
using EduCheck.Domain.Entities;
using EduCheck.Domain.Enums;
using EduCheck.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EduCheck.Infrastructure.Repositories;

public sealed class NotificationRepository(ApplicationDbContext db) : INotificationRepository
{
    public void Add(Notification notification) => db.Notifications.Add(notification);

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
