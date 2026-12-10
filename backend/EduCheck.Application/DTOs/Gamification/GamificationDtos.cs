namespace EduCheck.Application.DTOs.Gamification;

/// <summary>
/// Rag'batlantiruvchi belgi. Nomi va tavsifi frontendda tarjima qilinadi (<see cref="Code"/> bo'yicha).
/// </summary>
public sealed record BadgeDto(string Code, bool Earned, int Progress, int Target, DateTime? EarnedAtUtc);

public sealed record CompletedAssignmentDto(Guid AssignmentId, string Title, string SubjectName, decimal Score, decimal MaxScore,
    decimal Percent, int Xp, DateTime CompletedAtUtc);

/// <summary>Talabaning yutuqlari: tajriba ballari (XP), daraja, nishonlar va oxirgi bajarilgan topshiriqlar.</summary>
/// <param name="LevelStartXp">Joriy daraja boshlanadigan XP.</param>
/// <param name="NextLevelXp">Keyingi darajaga kerakli XP.</param>
public sealed record GamificationDto(
    int Xp,
    int Level,
    int LevelStartXp,
    int NextLevelXp,
    int CompletedAssignments,
    int TotalAssignments,
    int FullScores,
    int CurrentStreakDays,
    IReadOnlyList<BadgeDto> Badges,
    IReadOnlyList<CompletedAssignmentDto> Recent);
