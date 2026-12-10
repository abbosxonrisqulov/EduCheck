using System.ComponentModel.DataAnnotations;
using EduCheck.Domain.Enums;

namespace EduCheck.Application.DTOs.Assignments;

public sealed record AssignmentGroupDto(Guid GroupId, string GroupName, DateTime? DueAtUtcOverride);

public sealed record AssignmentDto(
    Guid Id,
    Guid SubjectId,
    string SubjectName,
    string Title,
    string Description,
    string? Topic,
    ProgrammingLanguage Language,
    AssignmentDifficulty Difficulty,
    AssignmentStatus Status,
    DateTime? PublishedAtUtc,
    DateTime DueAtUtc,
    decimal MaxScore,
    int MaxAttempts,
    int TimeLimitMs,
    int MemoryLimitKb,
    int TestCaseCount,
    int HiddenTestCaseCount,
    IReadOnlyList<AssignmentGroupDto> Groups,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc);

public sealed record SaveAssignmentRequest(
    [Required] Guid SubjectId,
    [Required, MaxLength(200)] string Title,
    [Required, MaxLength(20000)] string Description,
    [Required, EnumDataType(typeof(ProgrammingLanguage))] ProgrammingLanguage Language,
    [Required, EnumDataType(typeof(AssignmentDifficulty))] AssignmentDifficulty Difficulty,
    [Required] DateTime DueAtUtc,
    [Range(1, 1000)] decimal MaxScore,
    [Range(0, 100)] int MaxAttempts,
    [Range(100, 10000)] int TimeLimitMs,
    [Range(16 * 1024, 512 * 1024)] int MemoryLimitKb,
    [MaxLength(50)] IReadOnlyList<Guid>? GroupIds,
    [MaxLength(100)] string? Topic = null);

/// <summary>O'qituvchi uchun to'liq test holati (yashirin testlar ham). Talabaga bu DTO qaytarilmaydi.</summary>
public sealed record TestCaseDto(
    Guid Id,
    string Input,
    string ExpectedOutput,
    bool IsHidden,
    decimal Weight,
    int OrderIndex);

public sealed record SaveTestCaseRequest(
    [Required(AllowEmptyStrings = true), MaxLength(TestCaseRules.MaxLength)] string Input,
    [Required(AllowEmptyStrings = true), MaxLength(TestCaseRules.MaxLength)] string ExpectedOutput,
    bool IsHidden,
    [Range(0.01, 1000)] decimal Weight,
    int? OrderIndex);

public static class TestCaseRules
{
    /// <summary>Bitta test kirish/chiqishi uchun 64 KB (Judge0 cheklovlariga mos).</summary>
    public const int MaxLength = 65536;
}
