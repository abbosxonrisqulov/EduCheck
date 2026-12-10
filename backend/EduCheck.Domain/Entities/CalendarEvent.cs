using EduCheck.Domain.Common;
using EduCheck.Domain.Enums;

namespace EduCheck.Domain.Entities;

/// <summary>
/// Kalendar hodisasi: dars, imtihon yoki eslatma. <see cref="GroupId"/> berilsa, guruhning barcha a'zolariga ko'rinadi,
/// aks holda faqat yaratuvchining shaxsiy hodisasi.
/// </summary>
public class CalendarEvent : BaseEntity, IOwnedResource
{
    public required string Title { get; set; }
    public string? Description { get; set; }
    public CalendarEventType Type { get; set; } = CalendarEventType.Other;

    public DateTime StartsAtUtc { get; set; }
    public DateTime? EndsAtUtc { get; set; }

    public Guid? GroupId { get; set; }
    public Group? Group { get; set; }

    public Guid? SubjectId { get; set; }
    public Subject? Subject { get; set; }

    public Guid CreatedById { get; set; }
    public User? CreatedBy { get; set; }

    /// <summary>Hodisa oldidan eslatma yuborilgan vaqt (takroriy yuborilmasligi uchun).</summary>
    public DateTime? ReminderSentAtUtc { get; set; }

    public Guid OwnerId => CreatedById;
}
