using System.ComponentModel.DataAnnotations;
using EduCheck.Domain.Enums;

namespace EduCheck.Application.DTOs.Submissions;

/// <summary>Talaba ko'radigan topshiriq. Yashirin testlar haqida faqat soni beriladi.</summary>
public sealed record StudentAssignmentDto(
    Guid Id,
    Guid SubjectId,
    string SubjectName,
    string Title,
    ProgrammingLanguage Language,
    AssignmentDifficulty Difficulty,
    AssignmentStatus Status,
    DateTime DueAtUtc,
    decimal MaxScore,
    int MaxAttempts,
    int AttemptsUsed,
    decimal? BestScore,
    SubmissionStatus? LastSubmissionStatus,
    DateTime? LastSubmittedAtUtc);

/// <summary>Talabaga ko'rsatiladigan namunaviy (ochiq) test.</summary>
public sealed record SampleTestDto(int OrderIndex, string Input, string ExpectedOutput);

public sealed record StudentAssignmentDetailsDto(
    StudentAssignmentDto Assignment,
    string Description,
    int TimeLimitMs,
    int MemoryLimitKb,
    IReadOnlyList<SampleTestDto> SampleTests,
    int HiddenTestCount,
    bool CanSubmit,
    string? CannotSubmitReason);

public sealed record CreateSubmissionRequest(
    [Required, MaxLength(SubmissionRules.MaxSourceLength)] string SourceCode);

public static class SubmissionRules
{
    /// <summary>64 KB: oddiy o'quv masalasi uchun yetarli, Judge0 cheklovidan ancha past.</summary>
    public const int MaxSourceLength = 65536;
    /// <summary>Ketma-ket yuborishlar orasidagi minimal vaqt (spam va tasodifiy ikki marta bosishga qarshi).</summary>
    public static readonly TimeSpan MinInterval = TimeSpan.FromSeconds(10);
}

public sealed record SubmissionSummaryDto(
    Guid Id,
    Guid AssignmentId,
    int AttemptNumber,
    ProgrammingLanguage Language,
    SubmissionStatus Status,
    DateTime SubmittedAtUtc,
    bool IsLate,
    decimal? Score,
    decimal? MaxScore,
    int? PassedTests,
    int? TotalTests);

/// <summary>O'qituvchi ko'radigan urinish (talaba ismi bilan).</summary>
public sealed record TeacherSubmissionDto(
    Guid Id,
    Guid StudentId,
    string StudentName,
    string StudentEmail,
    int AttemptNumber,
    SubmissionStatus Status,
    DateTime SubmittedAtUtc,
    bool IsLate,
    decimal? Score,
    int? PassedTests,
    int? TotalTests);

/// <summary>
/// Bitta test natijasi. Talabaga yashirin test uchun kirish/chiqish ma'lumotlari berilmaydi (null), faqat holati.
/// </summary>
public sealed record TestResultDto(
    int OrderIndex,
    bool IsHidden,
    TestResultStatus Status,
    int? ExecutionTimeMs,
    int? MemoryUsedKb,
    string? Input,
    string? ExpectedOutput,
    string? ActualOutput,
    string? ErrorOutput);

public sealed record GradeDto(
    decimal AutoScore,
    decimal? OverrideScore,
    decimal FinalScore,
    decimal MaxScore,
    int PassedTests,
    int TotalTests,
    string? TeacherComment,
    DateTime GradedAtUtc);

public sealed record SubmissionDetailsDto(
    Guid Id,
    Guid AssignmentId,
    string AssignmentTitle,
    Guid StudentId,
    string StudentName,
    int AttemptNumber,
    ProgrammingLanguage Language,
    SubmissionStatus Status,
    DateTime SubmittedAtUtc,
    bool IsLate,
    string SourceCode,
    string? ErrorMessage,
    GradeDto? Grade,
    IReadOnlyList<TestResultDto> Results);

/// <summary>
/// Namunaviy testlarda sinab ko'rish (urinish sifatida saqlanmaydi, bahoga ta'sir qilmaydi).
/// <see cref="CustomInput"/> berilsa, faqat shu kirish bilan bajariladi.
/// </summary>
public sealed record RunCodeRequest(
    [Required, MaxLength(SubmissionRules.MaxSourceLength)] string SourceCode,
    [MaxLength(65536)] string? CustomInput);

public sealed record RunResultDto(
    int? OrderIndex,
    string Input,
    string? ExpectedOutput,
    TestResultStatus? Status,
    string? Stdout,
    string? Stderr,
    int? TimeMs,
    int? MemoryKb);

/// <summary>O'qituvchining qo'lda bahosi. <see cref="OverrideScore"/> null bo'lsa, avtomatik ball qaytadi.</summary>
public sealed record OverrideGradeRequest(
    [Range(0, 1000)] decimal? OverrideScore,
    [MaxLength(2000)] string? Comment);
