using EduCheck.Domain.Enums;

namespace EduCheck.Application.DTOs.Statistics;

/// <summary>Administrator uchun umumiy ko'rsatkichlar.</summary>
public sealed record OverviewDto(
    int Students,
    int Teachers,
    int Subjects,
    int Groups,
    int PublishedAssignments,
    int TotalSubmissions,
    int SubmissionsLast7Days,
    int QueueLength,
    int AiRequestsLast7Days,
    decimal? AverageScorePercent,
    IReadOnlyList<DailyCountDto> SubmissionsPerDay,
    DateTime GeneratedAtUtc);

public sealed record DailyCountDto(DateOnly Date, int Count);

public sealed record ScoreBucketDto(string Label, int Count);

/// <summary>Bitta test bo'yicha: talabalarning eng yaxshi urinishlarida necha foizi o'tgan.</summary>
public sealed record TestStatDto(int OrderIndex, bool IsHidden, int Attempts, int Passed, decimal PassRate);

public sealed record StatusCountDto(TestResultStatus Status, int Count);

/// <summary>Topshiriq statistikasi. Har bir talabaning eng yuqori ballli urinishi hisobga olinadi.</summary>
public sealed record AssignmentStatisticsDto(
    Guid AssignmentId,
    string Title,
    decimal MaxScore,
    int AssignedStudents,
    int SubmittedStudents,
    int TotalSubmissions,
    decimal? AverageScore,
    decimal? MedianScore,
    decimal? HighestScore,
    decimal? LowestScore,
    int FullScoreCount,
    int LateSubmissions,
    IReadOnlyList<ScoreBucketDto> ScoreDistribution,
    IReadOnlyList<TestStatDto> Tests,
    IReadOnlyList<StatusCountDto> FailureReasons);

public sealed record StudentGradeRowDto(
    Guid StudentId,
    string FullName,
    string Email,
    string Groups,
    int Attempts,
    decimal? BestScore,
    decimal MaxScore,
    DateTime? LastSubmittedAtUtc,
    Guid? BestSubmissionId);

public sealed record AssignmentGradesDto(Guid AssignmentId, string Title, string SubjectName, decimal MaxScore, IReadOnlyList<StudentGradeRowDto> Rows);

public sealed record RatingAssignmentDto(Guid Id, string Title, string SubjectName, decimal MaxScore);

public sealed record RatingRowDto(
    int Rank,
    Guid StudentId,
    string FullName,
    IReadOnlyList<decimal?> Scores,
    decimal Total,
    decimal Percent,
    int Completed);

/// <summary>Guruh reytingi: talabalarning har bir topshiriq bo'yicha eng yuqori bali va umumiy yig'indisi.</summary>
public sealed record GroupRatingDto(
    Guid GroupId,
    string GroupName,
    decimal MaxTotal,
    IReadOnlyList<RatingAssignmentDto> Assignments,
    IReadOnlyList<RatingRowDto> Rows);

public sealed record SubjectProgressDto(string SubjectName, int Assignments, int Completed, decimal EarnedScore, decimal MaxScore, decimal Percent);

/// <summary>Talabaning guruhdagi o'rni (boshqa talabalarning ismi va bali ko'rsatilmaydi).</summary>
public sealed record GroupRankDto(Guid GroupId, string GroupName, int Rank, int Of);

public sealed record StudentStatisticsDto(
    int Assignments,
    int Completed,
    int TotalSubmissions,
    decimal EarnedScore,
    decimal MaxScore,
    decimal Percent,
    IReadOnlyList<SubjectProgressDto> Subjects,
    IReadOnlyList<GroupRankDto> Ranks);
