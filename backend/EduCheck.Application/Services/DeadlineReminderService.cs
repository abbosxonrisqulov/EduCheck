using EduCheck.Application.Interfaces.Persistence;
using EduCheck.Domain.Entities;
using EduCheck.Domain.Enums;

namespace EduCheck.Application.Services;

public interface IDeadlineReminderService
{
    /// <summary>Muddati yaqinlashgan topshiriqlar bo'yicha eslatmalar yuboradi. Yuborilgan eslatmalar sonini qaytaradi.</summary>
    Task<int> SendDueRemindersAsync(CancellationToken ct = default);
}

/// <summary>
/// Muddatga <see cref="ReminderWindow"/> qolganda hali yechim yubormagan talabalarga bir martalik eslatma.
/// Fon ishlovchisi tomonidan davriy chaqiriladi; takroriy chaqiruv xavfsiz (eslatma qayta yuborilmaydi).
/// </summary>
public sealed class DeadlineReminderService(
    INotificationRepository notifications,
    IUnitOfWork unitOfWork,
    TimeProvider time) : IDeadlineReminderService
{
    public static readonly TimeSpan ReminderWindow = TimeSpan.FromHours(24);

    public async Task<int> SendDueRemindersAsync(CancellationToken ct = default)
    {
        var now = time.GetUtcNow().UtcDateTime;
        var candidates = await notifications.ListDeadlineReminderCandidatesAsync(now, now + ReminderWindow, ct);
        foreach (var c in candidates)
        {
            var left = c.DueAtUtc - now;
            var leftText = left.TotalHours >= 1 ? $"{(int)left.TotalHours} soat" : $"{Math.Max(1, (int)left.TotalMinutes)} daqiqa";
            notifications.Add(new Notification
            {
                UserId = c.StudentId,
                Type = NotificationType.DeadlineReminder,
                Title = "Muddat yaqinlashmoqda",
                Message = $"\"{c.AssignmentTitle}\" topshirig'ini topshirishga {leftText} qoldi. Siz hali yechim yubormagansiz.",
                Link = ReminderLink(c.AssignmentId)
            });
        }

        if (candidates.Count > 0)
        {
            await unitOfWork.SaveChangesAsync(ct);
        }

        return candidates.Count;
    }

    /// <summary>Eslatma havolasi: takroriy yuborishni aniqlash uchun ham ishlatiladi.</summary>
    public static string ReminderLink(Guid assignmentId) => $"/student/assignments/{assignmentId}";
}
