using EduCheck.Application.DTOs.Gamification;
using EduCheck.Application.Interfaces.Persistence;
using EduCheck.Domain.Enums;

namespace EduCheck.Application.Services;

public interface IGamificationService
{
    Task<GamificationDto> GetStudentAsync(Guid studentId, CancellationToken ct = default);
}

/// <summary>
/// Gamifikatsiya: yutuqlar talabaning mavjud urinishlari va baholaridan har safar qayta hisoblanadi
/// (alohida jadval yo'q, shuning uchun o'qituvchi bahoni o'zgartirsa, XP ham avtomatik yangilanadi).
/// <para>XP qoidalari (har bir topshiriq uchun eng yaxshi urinish bo'yicha):</para>
/// <list type="bullet">
/// <item>ball foizi (0–100 XP);</item>
/// <item>to'liq ball: +25, qiyinlik bonusi: o'rta +10, qiyin +25;</item>
/// <item>birinchi urinishda to'liq ball: +15;</item>
/// <item>muddatida topshirilgan (ball &gt; 0): +10.</item>
/// </list>
/// </summary>
public sealed class GamificationService(ISubmissionRepository submissions, IStatisticsRepository stats, TimeProvider time) : IGamificationService
{
    public const int FullScoreBonus = 25;
    public const int FirstTryBonus = 15;
    public const int OnTimeBonus = 10;
    public const int RecentLimit = 5;

    /// <summary>Nishonlar: kod va maqsad (tartib frontendda ko'rsatish tartibi).</summary>
    public static readonly IReadOnlyList<(string Code, int Target)> BadgeDefinitions =
    [
        ("first_steps", 1),
        ("first_full_score", 1),
        ("persistent", 5),
        ("perfectionist", 5),
        ("first_try", 3),
        ("punctual", 5),
        ("hard_nut", 1),
        ("never_give_up", 1),
        ("active_days", 7),
        ("marathoner", 15)
    ];

    public async Task<GamificationDto> GetStudentAsync(Guid studentId, CancellationToken ct = default)
    {
        var assignments = await submissions.ListStudentAssignmentsAsync(studentId, ct);
        var byId = assignments.ToDictionary(a => a.Id);
        var rows = (await stats.ListStudentScoresAsync(studentId, ct))
            .Where(r => byId.ContainsKey(r.AssignmentId))
            .OrderBy(r => r.SubmittedAtUtc)
            .ToList();

        // Har bir nishon uchun hodisalar vaqti: maqsadga yetgan hodisa vaqti nishon olingan vaqt.
        var events = BadgeDefinitions.ToDictionary(b => b.Code, _ => new List<DateTime>());
        var completed = new List<CompletedAssignmentDto>();
        var xp = 0;
        var fullScores = 0;

        if (rows.Count > 0)
        {
            events["first_steps"].Add(rows[0].SubmittedAtUtc);
        }

        foreach (var group in rows.GroupBy(r => r.AssignmentId))
        {
            var assignment = byId[group.Key];
            // Bajarilgan = kamida bitta urinish ball olgan (0 ball bajarilgan hisoblanmaydi).
            var graded = group.Where(r => r.FinalScore.HasValue).ToList();
            if (!graded.Any(r => r.FinalScore > 0))
            {
                continue;
            }

            var max = assignment.MaxScore;
            var best = graded.OrderByDescending(r => r.FinalScore).ThenBy(r => r.SubmittedAtUtc).First();
            var percent = Percent(best.FinalScore!.Value, max);
            var firstFull = graded.FirstOrDefault(r => r.FinalScore >= max);
            var gained = (int)Math.Round(Math.Min(percent, 100));

            var firstScored = graded.First(r => r.FinalScore > 0).SubmittedAtUtc;
            events["persistent"].Add(firstScored);
            events["marathoner"].Add(firstScored);

            if (firstFull is not null)
            {
                fullScores++;
                gained += FullScoreBonus + DifficultyBonus(assignment.Difficulty);
                events["first_full_score"].Add(firstFull.SubmittedAtUtc);
                events["perfectionist"].Add(firstFull.SubmittedAtUtc);
                if (firstFull.AttemptNumber == 1)
                {
                    gained += FirstTryBonus;
                    events["first_try"].Add(firstFull.SubmittedAtUtc);
                }

                if (assignment.Difficulty == AssignmentDifficulty.Hard)
                {
                    events["hard_nut"].Add(firstFull.SubmittedAtUtc);
                }

                if (firstFull.AttemptNumber >= 3)
                {
                    events["never_give_up"].Add(firstFull.SubmittedAtUtc);
                }
            }

            var onTime = graded.FirstOrDefault(r => !r.IsLate && r.FinalScore > 0);
            if (onTime is not null)
            {
                gained += OnTimeBonus;
                events["punctual"].Add(onTime.SubmittedAtUtc);
            }

            xp += gained;
            completed.Add(new CompletedAssignmentDto(assignment.Id, assignment.Title, assignment.SubjectName, best.FinalScore.Value, max,
                Math.Round(percent, 1), gained, (firstFull ?? best).SubmittedAtUtc));
        }

        var days = rows.Select(r => DateOnly.FromDateTime(r.SubmittedAtUtc)).Distinct().Order().ToList();
        events["active_days"].AddRange(days.Select(d => d.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc)));

        var badges = BadgeDefinitions.Select(b =>
        {
            var list = events[b.Code];
            list.Sort();
            var earned = list.Count >= b.Target;
            return new BadgeDto(b.Code, earned, Math.Min(list.Count, b.Target), b.Target, earned ? list[b.Target - 1] : null);
        }).ToList();

        var level = LevelFor(xp);
        return new GamificationDto(
            xp, level, XpForLevel(level), XpForLevel(level + 1),
            completed.Count, assignments.Count, fullScores,
            CurrentStreak(days, DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime)),
            badges,
            completed.OrderByDescending(c => c.CompletedAtUtc).Take(RecentLimit).ToList());
    }

    /// <summary>L-darajaga yetish uchun kerakli XP: 50·L·(L−1) → 0, 100, 300, 600, 1000, ...</summary>
    public static int XpForLevel(int level) => 50 * level * (level - 1);

    public static int LevelFor(int xp)
    {
        var level = 1;
        while (XpForLevel(level + 1) <= xp) level++;
        return level;
    }

    /// <summary>Bugun yoki kecha tugaydigan ketma-ket faol kunlar soni.</summary>
    public static int CurrentStreak(IReadOnlyList<DateOnly> sortedDays, DateOnly today)
    {
        if (sortedDays.Count == 0 || sortedDays[^1] < today.AddDays(-1))
        {
            return 0;
        }

        var streak = 1;
        for (var i = sortedDays.Count - 1; i > 0 && sortedDays[i - 1] == sortedDays[i].AddDays(-1); i--)
        {
            streak++;
        }

        return streak;
    }

    private static int DifficultyBonus(AssignmentDifficulty difficulty) => difficulty switch
    {
        AssignmentDifficulty.Hard => 25,
        AssignmentDifficulty.Medium => 10,
        _ => 0
    };

    private static decimal Percent(decimal value, decimal max) => max <= 0 ? 0 : value * 100 / max;
}
