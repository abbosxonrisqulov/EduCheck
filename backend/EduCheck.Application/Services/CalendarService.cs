using EduCheck.Application.Common;
using EduCheck.Application.Common.Exceptions;
using EduCheck.Application.DTOs.Calendar;
using EduCheck.Application.Interfaces.Persistence;
using EduCheck.Domain.Entities;
using EduCheck.Domain.Enums;

namespace EduCheck.Application.Services;

public interface ICalendarService
{
    /// <summary>Topshiriq muddatlari va hodisalar bitta ro'yxatda, vaqt bo'yicha tartiblangan.</summary>
    Task<IReadOnlyList<CalendarItemDto>> ListAsync(DateTime? fromUtc, DateTime? toUtc, Actor actor, CancellationToken ct = default);
    Task<CalendarEventDto> CreateAsync(SaveCalendarEventRequest request, Actor actor, CancellationToken ct = default);
    Task<CalendarEventDto> UpdateAsync(Guid id, SaveCalendarEventRequest request, Actor actor, CancellationToken ct = default);
    Task DeleteAsync(Guid id, Actor actor, CancellationToken ct = default);
    /// <summary>Yaqinlashgan hodisalar bo'yicha bir martalik eslatmalar. Yuborilgan bildirishnomalar sonini qaytaradi.</summary>
    Task<int> SendEventRemindersAsync(CancellationToken ct = default);
}

/// <summary>
/// Dars va topshiriqlar kalendari. Topshiriq muddatlari alohida saqlanmaydi: ular topshiriqlardan olinadi
/// (talabaga faqat o'ziga berilganlari, o'qituvchiga o'z fanlaridagilari). Hodisalar (dars, imtihon, eslatma)
/// guruh uchun yoki shaxsiy bo'ladi; guruh hodisasini faqat o'qituvchi yoki administrator yaratadi.
/// </summary>
public sealed class CalendarService(
    ICalendarRepository calendar,
    ISubmissionRepository submissions,
    IAssignmentRepository assignments,
    IGroupRepository groups,
    ISubjectRepository subjects,
    INotificationRepository notifications,
    IActivityLogRepository activityLogs,
    IUnitOfWork unitOfWork,
    TimeProvider time) : ICalendarService
{
    /// <summary>Bir so'rovda ko'rsatiladigan eng uzun davr.</summary>
    public static readonly TimeSpan MaxRange = TimeSpan.FromDays(100);
    /// <summary>Hodisadan qancha oldin eslatma yuboriladi.</summary>
    public static readonly TimeSpan ReminderWindow = TimeSpan.FromHours(24);
    public const string CalendarLink = "/calendar";

    private DateTime Now => time.GetUtcNow().UtcDateTime;

    public async Task<IReadOnlyList<CalendarItemDto>> ListAsync(DateTime? fromUtc, DateTime? toUtc, Actor actor, CancellationToken ct = default)
    {
        var from = fromUtc is { } f ? ToUtc(f) : new DateTime(Now.Year, Now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var to = toUtc is { } t ? ToUtc(t) : from.AddMonths(1);
        if (to <= from)
        {
            throw new ValidationFailedException("Davr oxiri boshidan keyin bo'lishi kerak.");
        }

        if (to - from > MaxRange)
        {
            throw new ValidationFailedException($"Davr {MaxRange.TotalDays:0} kundan oshmasligi kerak.");
        }

        var items = new List<CalendarItemDto>();

        if (actor.Role == UserRole.Student)
        {
            var mine = await submissions.ListStudentAssignmentsAsync(actor.Id, ct);
            items.AddRange(mine.Where(a => a.DueAtUtc >= from && a.DueAtUtc < to).Select(a => new CalendarItemDto(
                $"deadline-{a.Id}", CalendarItemKind.Deadline, a.Title, null, a.DueAtUtc, null, null, a.Id, null, null,
                a.SubjectId, a.SubjectName, false, false, a.AttemptsUsed > 0)));
        }
        else
        {
            var list = await assignments.ListAsync(new AssignmentFilter(TeacherId: actor.IsAdmin ? null : actor.Id), ct);
            foreach (var a in list.Where(a => a.Status != AssignmentStatus.Draft))
            {
                // Asosiy muddat (alohida muddati yo'q guruhlar uchun) va guruhga alohida belgilangan muddatlar.
                var regular = a.Groups.Where(g => !g.DueAtUtcOverride.HasValue).Select(g => g.GroupName).ToList();
                if (a.DueAtUtc >= from && a.DueAtUtc < to && (regular.Count > 0 || a.Groups.Count == 0))
                {
                    items.Add(Deadline($"deadline-{a.Id}", a, a.DueAtUtc, null, regular.Count == 0 ? null : string.Join(", ", regular)));
                }

                foreach (var g in a.Groups.Where(g => g.DueAtUtcOverride is { } d && d >= from && d < to))
                {
                    items.Add(Deadline($"deadline-{a.Id}-{g.GroupId}", a, g.DueAtUtcOverride!.Value, g.GroupId, g.GroupName));
                }
            }
        }

        var events = await calendar.ListVisibleAsync(actor.Id, actor.IsAdmin, from, to, ct);
        items.AddRange(events.Select(e => new CalendarItemDto(
            $"event-{e.Id}", ToKind(e.Type), e.Title, e.Description, e.StartsAtUtc, e.EndsAtUtc, e.Id, null,
            e.GroupId, e.GroupName, e.SubjectId, e.SubjectName, e.GroupId is null, CanEdit(e.CreatedById, actor), null)));

        return items.OrderBy(i => i.StartsAtUtc).ThenBy(i => i.Kind).ThenBy(i => i.Title).ToList();
    }

    public async Task<CalendarEventDto> CreateAsync(SaveCalendarEventRequest request, Actor actor, CancellationToken ct = default)
    {
        await ValidateAsync(request, actor, ct);
        var entity = new CalendarEvent
        {
            Title = request.Title.Trim(),
            CreatedById = actor.Id
        };
        Apply(entity, request);
        calendar.Add(entity);
        Log("calendar.created", entity.Id, actor);
        await unitOfWork.SaveChangesAsync(ct);
        return (await calendar.GetDtoAsync(entity.Id, ct))!;
    }

    public async Task<CalendarEventDto> UpdateAsync(Guid id, SaveCalendarEventRequest request, Actor actor, CancellationToken ct = default)
    {
        var entity = await GetEditableAsync(id, actor, ct);
        await ValidateAsync(request, actor, ct);
        var startChanged = entity.StartsAtUtc != ToUtc(request.StartsAtUtc);
        entity.Title = request.Title.Trim();
        Apply(entity, request);
        if (startChanged)
        {
            entity.ReminderSentAtUtc = null; // yangi vaqt uchun eslatma qayta yuboriladi
        }

        entity.MarkUpdated();
        Log("calendar.updated", entity.Id, actor);
        await unitOfWork.SaveChangesAsync(ct);
        return (await calendar.GetDtoAsync(entity.Id, ct))!;
    }

    public async Task DeleteAsync(Guid id, Actor actor, CancellationToken ct = default)
    {
        var entity = await GetEditableAsync(id, actor, ct);
        calendar.Remove(entity);
        Log("calendar.deleted", entity.Id, actor);
        await unitOfWork.SaveChangesAsync(ct);
    }

    public async Task<int> SendEventRemindersAsync(CancellationToken ct = default)
    {
        var now = Now;
        var pending = await calendar.ListPendingRemindersAsync(now, now + ReminderWindow, ct);
        var sent = 0;
        foreach (var e in pending)
        {
            var recipients = new HashSet<Guid> { e.CreatedById };
            if (e.GroupId is { } groupId)
            {
                recipients.UnionWith(await groups.GetMemberUserIdsAsync(groupId, ct));
            }

            var left = e.StartsAtUtc - now;
            var leftText = left.TotalHours >= 1 ? $"{(int)left.TotalHours} soat" : $"{Math.Max(1, (int)left.TotalMinutes)} daqiqa";
            foreach (var userId in recipients)
            {
                notifications.Add(new Notification
                {
                    UserId = userId,
                    Type = NotificationType.EventReminder,
                    Title = $"{TypeName(e.Type)}: {e.Title}",
                    Message = $"\"{e.Title}\" boshlanishiga {leftText} qoldi.",
                    Link = CalendarLink
                });
                sent++;
            }

            e.ReminderSentAtUtc = now;
        }

        if (pending.Count > 0)
        {
            await unitOfWork.SaveChangesAsync(ct);
        }

        return sent;
    }

    private async Task ValidateAsync(SaveCalendarEventRequest request, Actor actor, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Title))
        {
            throw new ValidationFailedException("Sarlavha majburiy.");
        }

        if (request.EndsAtUtc is { } end && ToUtc(end) < ToUtc(request.StartsAtUtc))
        {
            throw new ValidationFailedException("Tugash vaqti boshlanish vaqtidan oldin bo'lishi mumkin emas.");
        }

        if (request.GroupId is { } groupId)
        {
            if (actor.Role == UserRole.Student)
            {
                throw new ForbiddenException("Talaba faqat shaxsiy hodisa yarata oladi.");
            }

            if (await groups.GetDtoAsync(groupId, ct) is null)
            {
                throw new ValidationFailedException("Guruh topilmadi.");
            }
        }

        if (request.SubjectId is { } subjectId && await subjects.GetDtoAsync(subjectId, ct) is null)
        {
            throw new ValidationFailedException("Fan topilmadi.");
        }
    }

    private async Task<CalendarEvent> GetEditableAsync(Guid id, Actor actor, CancellationToken ct)
    {
        var entity = await calendar.GetByIdAsync(id, ct);
        // Boshqa foydalanuvchining shaxsiy hodisasi borligini oshkor qilmaymiz.
        var visible = entity is not null &&
                      (entity.CreatedById == actor.Id ||
                       entity.GroupId is { } g && (actor.IsAdmin || await calendar.CanSeeGroupAsync(actor.Id, g, ct)));
        if (!visible)
        {
            throw new NotFoundException("Hodisa topilmadi.");
        }

        if (!CanEdit(entity!.CreatedById, actor))
        {
            throw new ForbiddenException("Hodisani faqat uni yaratgan foydalanuvchi yoki administrator o'zgartira oladi.");
        }

        return entity;
    }

    private static CalendarItemDto Deadline(string id, DTOs.Assignments.AssignmentDto a, DateTime due, Guid? groupId, string? groupName) =>
        new(id, CalendarItemKind.Deadline, a.Title, null, due, null, null, a.Id, groupId, groupName, a.SubjectId, a.SubjectName,
            false, false, null);

    private static bool CanEdit(Guid createdById, Actor actor) => actor.IsAdmin || createdById == actor.Id;

    private static void Apply(CalendarEvent entity, SaveCalendarEventRequest request)
    {
        entity.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        entity.Type = request.Type;
        entity.StartsAtUtc = ToUtc(request.StartsAtUtc);
        entity.EndsAtUtc = request.EndsAtUtc is { } end ? ToUtc(end) : null;
        entity.GroupId = request.GroupId;
        entity.SubjectId = request.SubjectId;
    }

    private static CalendarItemKind ToKind(CalendarEventType type) => type switch
    {
        CalendarEventType.Lesson => CalendarItemKind.Lesson,
        CalendarEventType.Exam => CalendarItemKind.Exam,
        CalendarEventType.Reminder => CalendarItemKind.Reminder,
        _ => CalendarItemKind.Other
    };

    private static string TypeName(CalendarEventType type) => type switch
    {
        CalendarEventType.Lesson => "Dars",
        CalendarEventType.Exam => "Imtihon",
        CalendarEventType.Reminder => "Eslatma",
        _ => "Hodisa"
    };

    private static DateTime ToUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };

    private void Log(string action, Guid id, Actor actor) => activityLogs.Add(new ActivityLog
    {
        Action = action,
        UserId = actor.Id,
        EntityName = nameof(CalendarEvent),
        EntityId = id
    });
}
