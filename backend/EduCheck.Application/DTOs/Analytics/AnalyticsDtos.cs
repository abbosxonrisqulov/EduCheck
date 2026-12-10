using EduCheck.Domain.Enums;

namespace EduCheck.Application.DTOs.Analytics;

/// <summary>Kengaytirilgan analitika filtrlari (hammasi ixtiyoriy).</summary>
public sealed record AnalyticsFilter(Guid? GroupId = null, Guid? SubjectId = null);

/// <summary>
/// Kengaytirilgan analitika: qaysi mavzularda xato ko'p, qaysi topshiriq va testlar qiyin, guruhlarning umumiy natijasi.
/// Har bir talabaning topshiriq bo'yicha eng yuqori ballli urinishi hisobga olinadi.
/// </summary>
public sealed record AnalyticsDto(
    AnalyticsSummaryDto Summary,
    IReadOnlyList<TopicAnalyticsDto> Topics,
    IReadOnlyList<AssignmentDifficultyDto> Assignments,
    IReadOnlyList<TestDifficultyDto> HardestTests,
    IReadOnlyList<GroupAnalyticsDto> Groups,
    DateTime GeneratedAtUtc);

/// <param name="CompletionRate">Talaba-topshiriq juftliklaridan necha foizida yechim yuborilgan.</param>
public sealed record AnalyticsSummaryDto(int Assignments, int Students, int Submissions, decimal? AveragePercent, decimal CompletionRate);

/// <summary>
/// Mavzu bo'yicha natija. <see cref="Topic"/> = null: mavzu ko'rsatilmagan topshiriqlar.
/// Ro'yxat eng ko'p xato qilingan mavzudan boshlab tartiblanadi (o'rtacha foiz o'sishi bo'yicha).
/// </summary>
public sealed record TopicAnalyticsDto(
    string? Topic,
    int Assignments,
    int Results,
    decimal? AveragePercent,
    int FailedTests,
    decimal FailedTestRate,
    TestResultStatus? MostCommonError);

/// <summary>
/// Topshiriq qiyinligi: o'qituvchi belgilagan (<see cref="DeclaredDifficulty"/>) va natijalardan kelib chiqqan
/// (<see cref="ActualDifficulty"/>: o'rtacha ≥ 75% oson, ≥ 50% o'rta, aks holda qiyin).
/// </summary>
public sealed record AssignmentDifficultyDto(
    Guid AssignmentId,
    string Title,
    string SubjectName,
    string? Topic,
    AssignmentDifficulty DeclaredDifficulty,
    AssignmentDifficulty? ActualDifficulty,
    int AssignedStudents,
    int SubmittedStudents,
    decimal? AveragePercent,
    decimal? FullScoreRate,
    decimal AverageAttempts);

/// <summary>Eng ko'p yiqilgan testlar (talabalarning eng yaxshi urinishlari bo'yicha).</summary>
public sealed record TestDifficultyDto(
    Guid AssignmentId,
    string AssignmentTitle,
    int OrderIndex,
    bool IsHidden,
    int Attempts,
    int Passed,
    decimal PassRate,
    TestResultStatus? MostCommonError);

public sealed record GroupAnalyticsDto(
    Guid GroupId,
    string GroupName,
    int Students,
    int Assignments,
    decimal? AveragePercent,
    decimal CompletionRate,
    int FullScores);
