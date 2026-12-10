using EduCheck.Application.DTOs.Calendar;
using EduCheck.Application.Interfaces.Persistence;
using EduCheck.Domain.Entities;
using EduCheck.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EduCheck.Infrastructure.Repositories;

public sealed class CalendarRepository(ApplicationDbContext db) : ICalendarRepository
{
    public Task<CalendarEvent?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        db.CalendarEvents.FirstOrDefaultAsync(e => e.Id == id, ct);

    public Task<CalendarEventDto?> GetDtoAsync(Guid id, CancellationToken ct = default) =>
        Project(db.CalendarEvents.Where(e => e.Id == id)).FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<CalendarEventDto>> ListVisibleAsync(Guid userId, bool allGroupEvents, DateTime fromUtc, DateTime toUtc,
        CancellationToken ct = default) =>
        await Project(db.CalendarEvents
                .Where(e => e.StartsAtUtc < toUtc && (e.EndsAtUtc ?? e.StartsAtUtc) >= fromUtc)
                .Where(e => e.CreatedById == userId ||
                            (e.GroupId != null &&
                             (allGroupEvents ||
                              e.Group!.CuratorId == userId ||
                              e.Group.Members.Any(m => m.UserId == userId))))
                .OrderBy(e => e.StartsAtUtc).ThenBy(e => e.Title))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<CalendarEvent>> ListPendingRemindersAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct = default) =>
        await db.CalendarEvents
            .Where(e => e.ReminderSentAtUtc == null && e.StartsAtUtc >= fromUtc && e.StartsAtUtc <= toUtc)
            .OrderBy(e => e.StartsAtUtc)
            .ToListAsync(ct);

    public Task<bool> CanSeeGroupAsync(Guid userId, Guid groupId, CancellationToken ct = default) =>
        db.Groups.AnyAsync(g => g.Id == groupId && (g.CuratorId == userId || g.Members.Any(m => m.UserId == userId)), ct);

    public void Add(CalendarEvent calendarEvent) => db.CalendarEvents.Add(calendarEvent);

    public void Remove(CalendarEvent calendarEvent) => db.CalendarEvents.Remove(calendarEvent);

    private static IQueryable<CalendarEventDto> Project(IQueryable<CalendarEvent> query) => query.AsNoTracking().Select(e => new CalendarEventDto(
        e.Id, e.Title, e.Description, e.Type, e.StartsAtUtc, e.EndsAtUtc,
        e.GroupId, e.Group == null ? null : e.Group.Name,
        e.SubjectId, e.Subject == null ? null : e.Subject.Name,
        e.CreatedById, e.CreatedAtUtc));
}
