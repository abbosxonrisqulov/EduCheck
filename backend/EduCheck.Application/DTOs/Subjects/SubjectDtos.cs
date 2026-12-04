using System.ComponentModel.DataAnnotations;

namespace EduCheck.Application.DTOs.Subjects;

public sealed record SubjectDto(
    Guid Id,
    string Name,
    string Code,
    string? Description,
    Guid TeacherId,
    string TeacherName,
    int AssignmentCount,
    DateTime CreatedAtUtc);

/// <summary>
/// Fan yaratish/tahrirlash. <see cref="TeacherId"/> ni faqat Admin beradi;
/// o'qituvchi yaratgan fan avtomatik unga biriktiriladi.
/// </summary>
public sealed record SaveSubjectRequest(
    [Required, MaxLength(200)] string Name,
    [Required, MaxLength(32), RegularExpression(SubjectRules.CodePattern, ErrorMessage = SubjectRules.CodeMessage)] string Code,
    [MaxLength(2000)] string? Description,
    Guid? TeacherId);

public static class SubjectRules
{
    public const string CodePattern = @"^[A-Za-z0-9\-_.]{2,32}$";
    public const string CodeMessage = "Kod 2-32 belgi: lotin harflari, raqamlar, '-', '_' yoki '.'.";
}
