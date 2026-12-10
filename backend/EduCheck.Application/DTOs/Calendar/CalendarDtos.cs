using System.ComponentModel.DataAnnotations;
using EduCheck.Domain.Enums;

namespace EduCheck.Application.DTOs.Calendar;

/// <summary>Kalendardagi element turi: topshiriq muddati yoki kalendar hodisasi turi.</summary>
public enum CalendarItemKind
{
    Deadline = 1,
    Lesson = 2,
    Exam = 3,
    Reminder = 4,
    Other = 5
}

/// <summary>
/// Kalendardagi bitta element. Topshiriq muddati uchun <see cref="AssignmentId"/>, hodisa uchun <see cref="EventId"/> to'ldiriladi.
/// <see cref="Completed"/>: talaba uchun topshiriqqa yechim yuborilganmi (boshqa hollarda null).
/// </summary>
public sealed record CalendarItemDto(
    string Id,
    CalendarItemKind Kind,
    string Title,
    string? Description,
    DateTime StartsAtUtc,
    DateTime? EndsAtUtc,
    Guid? EventId,
    Guid? AssignmentId,
    Guid? GroupId,
    string? GroupName,
    Guid? SubjectId,
    string? SubjectName,
    bool IsPersonal,
    bool CanEdit,
    bool? Completed);

public sealed record CalendarEventDto(
    Guid Id,
    string Title,
    string? Description,
    CalendarEventType Type,
    DateTime StartsAtUtc,
    DateTime? EndsAtUtc,
    Guid? GroupId,
    string? GroupName,
    Guid? SubjectId,
    string? SubjectName,
    Guid CreatedById,
    DateTime CreatedAtUtc);

/// <summary>
/// Hodisa yaratish/o'zgartirish. Talaba faqat shaxsiy hodisa (guruhsiz) yarata oladi;
/// o'qituvchi va administrator guruh uchun ham.
/// </summary>
public sealed record SaveCalendarEventRequest(
    [Required, MaxLength(200)] string Title,
    [MaxLength(2000)] string? Description,
    [Required, EnumDataType(typeof(CalendarEventType))] CalendarEventType Type,
    [Required] DateTime StartsAtUtc,
    DateTime? EndsAtUtc,
    Guid? GroupId,
    Guid? SubjectId);
