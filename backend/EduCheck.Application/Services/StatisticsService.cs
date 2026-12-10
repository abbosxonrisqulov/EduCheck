using EduCheck.Application.Common;
using EduCheck.Application.Common.Exceptions;
using EduCheck.Application.DTOs.Statistics;
using EduCheck.Application.Interfaces.Persistence;
using EduCheck.Application.Interfaces.Reports;
using EduCheck.Domain.Entities;
using EduCheck.Domain.Enums;

namespace EduCheck.Application.Services;

public interface IStatisticsService
{
    Task<OverviewDto> GetOverviewAsync(CancellationToken ct = default);
    Task<AssignmentStatisticsDto> GetAssignmentAsync(Guid assignmentId, Actor actor, CancellationToken ct = default);
    Task<AssignmentGradesDto> GetAssignmentGradesAsync(Guid assignmentId, Actor actor, CancellationToken ct = default);
    Task<GroupRatingDto> GetGroupRatingAsync(Guid groupId, Guid? subjectId, Actor actor, CancellationToken ct = default);
    Task<StudentStatisticsDto> GetStudentAsync(Guid studentId, CancellationToken ct = default);
    Task<ReportFile> ExportAssignmentGradesAsync(Guid assignmentId, ReportFormat format, Actor actor, CancellationToken ct = default);
    Task<ReportFile> ExportGroupRatingAsync(Guid groupId, Guid? subjectId, ReportFormat format, Actor actor, CancellationToken ct = default);
}

/// <summary>
/// Statistika va reyting. Har bir talaba uchun topshiriq bo'yicha <b>eng yuqori ballli urinish</b> hisobga olinadi
/// (o'qituvchi qo'lda o'zgartirgan ball avtomatik balldan ustun). O'qituvchi faqat o'z fanlaridagi topshiriqlarni ko'radi.
/// Talabaga boshqa talabalarning ismi va bali ko'rsatilmaydi, faqat o'zining guruhdagi o'rni.
/// </summary>
public sealed class StatisticsService(
    IStatisticsRepository stats,
    IAssignmentRepository assignments,
    IGroupRepository groups,
    ISubmissionRepository submissions,
    IOverviewCache overviewCache,
    IReportExporter exporter,
    TimeProvider time) : IStatisticsService
{
    private DateTime Now => time.GetUtcNow().UtcDateTime;

    public Task<OverviewDto> GetOverviewAsync(CancellationToken ct = default) =>
        overviewCache.GetOrCreateAsync(token => stats.GetOverviewAsync(Now, token), ct);

    public async Task<AssignmentStatisticsDto> GetAssignmentAsync(Guid assignmentId, Actor actor, CancellationToken ct = default)
    {
        var assignment = await GetAccessibleAssignmentAsync(assignmentId, actor, ct);
        var students = await stats.ListAssignedStudentsAsync(assignmentId, ct);
        var rows = await stats.ListSubmissionScoresAsync([assignmentId], ct);
        var best = BestPerStudent(rows).Values.ToList();
        var scores = best.Where(b => b.FinalScore.HasValue).Select(b => b.FinalScore!.Value).OrderBy(x => x).ToList();
        var results = await stats.ListLatestResultsAsync(best.Select(b => b.Id).ToList(), ct);

        var tests = results.GroupBy(r => (r.OrderIndex, r.IsHidden))
            .OrderBy(g => g.Key.OrderIndex)
            .Select(g =>
            {
                var passed = g.Count(r => r.Status == TestResultStatus.Passed);
                return new TestStatDto(g.Key.OrderIndex, g.Key.IsHidden, g.Count(), passed, Percent(passed, g.Count()));
            })
            .ToList();
        var failures = results.Where(r => r.Status != TestResultStatus.Passed)
            .GroupBy(r => r.Status)
            .OrderByDescending(g => g.Count())
            .Select(g => new StatusCountDto(g.Key, g.Count()))
            .ToList();

        return new AssignmentStatisticsDto(
            assignment.Id, assignment.Title, assignment.MaxScore,
            students.Count, best.Count, rows.Count,
            scores.Count == 0 ? null : Math.Round(scores.Average(), 2),
            scores.Count == 0 ? null : Median(scores),
            scores.Count == 0 ? null : scores[^1],
            scores.Count == 0 ? null : scores[0],
            scores.Count(s => s >= assignment.MaxScore),
            rows.Count(r => r.IsLate),
            Distribution(scores, assignment.MaxScore),
            tests,
            failures);
    }

    public async Task<AssignmentGradesDto> GetAssignmentGradesAsync(Guid assignmentId, Actor actor, CancellationToken ct = default)
    {
        var assignment = await GetAccessibleAssignmentAsync(assignmentId, actor, ct);
        var students = await stats.ListAssignedStudentsAsync(assignmentId, ct);
        var rows = await stats.ListSubmissionScoresAsync([assignmentId], ct);
        var best = BestPerStudent(rows);
        var byStudent = rows.ToLookup(r => r.StudentId);

        var result = students.Select(s =>
        {
            var attempts = byStudent[s.Id].ToList();
            best.TryGetValue(s.Id, out var b);
            return new StudentGradeRowDto(
                s.Id, s.FullName, s.Email, s.GroupNames, attempts.Count, b?.FinalScore, assignment.MaxScore,
                attempts.Count == 0 ? null : attempts.Max(a => a.SubmittedAtUtc), b?.Id);
        }).ToList();

        return new AssignmentGradesDto(assignment.Id, assignment.Title, assignment.Subject?.Name ?? string.Empty, assignment.MaxScore, result);
    }

    public async Task<GroupRatingDto> GetGroupRatingAsync(Guid groupId, Guid? subjectId, Actor actor, CancellationToken ct = default)
    {
        if (actor.Role == UserRole.Student)
        {
            throw new ForbiddenException("Reytingni faqat o'qituvchi va administrator ko'radi.");
        }

        var group = await groups.GetDtoAsync(groupId, ct) ?? throw new NotFoundException("Guruh topilmadi.");
        return await BuildRatingAsync(groupId, group.Name, actor.IsAdmin ? null : actor.Id, subjectId, ct);
    }

    public async Task<StudentStatisticsDto> GetStudentAsync(Guid studentId, CancellationToken ct = default)
    {
        var mine = await submissions.ListStudentAssignmentsAsync(studentId, ct);
        var subjects = mine.GroupBy(a => a.SubjectName)
            .OrderBy(g => g.Key)
            .Select(g =>
            {
                var earned = g.Sum(a => a.BestScore ?? 0);
                var max = g.Sum(a => a.MaxScore);
                return new SubjectProgressDto(g.Key, g.Count(), g.Count(a => a.BestScore.HasValue), earned, max, Percent(earned, max));
            })
            .ToList();

        var ranks = new List<GroupRankDto>();
        foreach (var group in await stats.ListStudentGroupsAsync(studentId, ct))
        {
            var rating = await BuildRatingAsync(group.Id, group.Name, null, null, ct);
            var row = rating.Rows.FirstOrDefault(r => r.StudentId == studentId);
            if (row is not null && rating.Assignments.Count > 0)
            {
                ranks.Add(new GroupRankDto(group.Id, group.Name, row.Rank, rating.Rows.Count));
            }
        }

        var totalEarned = mine.Sum(a => a.BestScore ?? 0);
        var totalMax = mine.Sum(a => a.MaxScore);
        return new StudentStatisticsDto(
            mine.Count, mine.Count(a => a.BestScore.HasValue), mine.Sum(a => a.AttemptsUsed),
            totalEarned, totalMax, Percent(totalEarned, totalMax), subjects, ranks);
    }

    public async Task<ReportFile> ExportAssignmentGradesAsync(Guid assignmentId, ReportFormat format, Actor actor, CancellationToken ct = default)
    {
        var grades = await GetAssignmentGradesAsync(assignmentId, actor, ct);
        var table = new ReportTable(
            $"{grades.Title}: baholar",
            $"{grades.SubjectName} · maksimal ball {grades.MaxScore:0.##}",
            ["№", "Talaba", "Email", "Guruh", "Urinishlar", "Eng yuqori ball", "Foiz", "Oxirgi yuborish (UTC)"],
            grades.Rows.Select((r, i) => (IReadOnlyList<object?>)
            [
                i + 1, r.FullName, r.Email, r.Groups, r.Attempts, r.BestScore,
                r.BestScore is { } s ? Percent(s, r.MaxScore) : null,
                r.LastSubmittedAtUtc
            ]).ToList(),
            Now);
        return exporter.Export(table, format, $"baholar-{Slug(grades.Title)}");
    }

    public async Task<ReportFile> ExportGroupRatingAsync(Guid groupId, Guid? subjectId, ReportFormat format, Actor actor, CancellationToken ct = default)
    {
        var rating = await GetGroupRatingAsync(groupId, subjectId, actor, ct);
        var columns = new List<string> { "O'rin", "Talaba" };
        columns.AddRange(rating.Assignments.Select(a => $"{a.Title} ({a.MaxScore:0.##})"));
        columns.AddRange(["Jami", "Foiz", "Bajarilgan"]);

        var rows = rating.Rows.Select(r =>
        {
            var cells = new List<object?> { r.Rank, r.FullName };
            cells.AddRange(r.Scores.Cast<object?>());
            cells.AddRange([r.Total, r.Percent, $"{r.Completed}/{rating.Assignments.Count}"]);
            return (IReadOnlyList<object?>)cells;
        }).ToList();

        var table = new ReportTable($"{rating.GroupName}: reyting", $"Maksimal jami ball {rating.MaxTotal:0.##}", columns, rows, Now);
        return exporter.Export(table, format, $"reyting-{Slug(rating.GroupName)}");
    }

    private async Task<GroupRatingDto> BuildRatingAsync(Guid groupId, string groupName, Guid? teacherId, Guid? subjectId, CancellationToken ct)
    {
        var list = await stats.ListGroupAssignmentsAsync(groupId, teacherId, subjectId, ct);
        var students = await stats.ListGroupStudentsAsync(groupId, ct);
        var rows = list.Count == 0 ? [] : await stats.ListSubmissionScoresAsync(list.Select(a => a.Id).ToList(), ct);
        var bestScore = rows.Where(r => r.FinalScore.HasValue)
            .GroupBy(r => (r.StudentId, r.AssignmentId))
            .ToDictionary(g => g.Key, g => g.Max(r => r.FinalScore!.Value));
        var maxTotal = list.Sum(a => a.MaxScore);

        var unranked = students.Select(s =>
            {
                var scores = list.Select(a => bestScore.TryGetValue((s.Id, a.Id), out var v) ? v : (decimal?)null).ToList();
                var total = scores.Sum(x => x ?? 0);
                return (Student: s, Scores: scores, Total: total, Completed: scores.Count(x => x.HasValue));
            })
            .OrderByDescending(r => r.Total).ThenByDescending(r => r.Completed).ThenBy(r => r.Student.FullName)
            .ToList();

        // Teng ballilar bir xil o'rinni egallaydi (1, 1, 3, ...).
        var ranked = new List<RatingRowDto>(unranked.Count);
        for (var i = 0; i < unranked.Count; i++)
        {
            var r = unranked[i];
            var rank = i > 0 && unranked[i - 1].Total == r.Total && unranked[i - 1].Completed == r.Completed ? ranked[i - 1].Rank : i + 1;
            ranked.Add(new RatingRowDto(rank, r.Student.Id, r.Student.FullName, r.Scores, r.Total, Percent(r.Total, maxTotal), r.Completed));
        }

        return new GroupRatingDto(groupId, groupName, maxTotal, list, ranked);
    }

    private async Task<Assignment> GetAccessibleAssignmentAsync(Guid assignmentId, Actor actor, CancellationToken ct)
    {
        var assignment = await assignments.GetByIdAsync(assignmentId, ct) ?? throw new NotFoundException("Topshiriq topilmadi.");
        if (!actor.IsAdmin && (actor.Role != UserRole.Teacher || assignment.Subject?.TeacherId != actor.Id))
        {
            throw new ForbiddenException("Bu topshiriq statistikasini ko'rishga ruxsatingiz yo'q.");
        }

        return assignment;
    }

    /// <summary>Har bir talabaning eng yuqori ballli urinishi (teng bo'lsa, keyingisi). Bahosi yo'qlar faqat baholi urinish bo'lmasa.</summary>
    private static Dictionary<Guid, SubmissionScoreRow> BestPerStudent(IEnumerable<SubmissionScoreRow> rows) =>
        rows.GroupBy(r => r.StudentId)
            .ToDictionary(
                g => g.Key,
                g => g.OrderByDescending(r => r.FinalScore.HasValue).ThenByDescending(r => r.FinalScore).ThenByDescending(r => r.AttemptNumber).First());

    private static IReadOnlyList<ScoreBucketDto> Distribution(IReadOnlyList<decimal> scores, decimal maxScore)
    {
        var buckets = new int[5];
        foreach (var score in scores)
        {
            var percent = maxScore <= 0 ? 0 : score * 100 / maxScore;
            buckets[Math.Clamp((int)(percent / 20), 0, 4)]++; // 100% oxirgi guruhga tushadi
        }

        return buckets.Select((count, i) => new ScoreBucketDto($"{i * 20}–{(i + 1) * 20}%", count)).ToList();
    }

    private static decimal Median(IReadOnlyList<decimal> sorted) =>
        sorted.Count % 2 == 1 ? sorted[sorted.Count / 2] : Math.Round((sorted[sorted.Count / 2 - 1] + sorted[sorted.Count / 2]) / 2, 2);

    private static decimal Percent(decimal value, decimal max) => max <= 0 ? 0 : Math.Round(value * 100 / max, 1);

    private static string Slug(string value)
    {
        var chars = value.ToLowerInvariant().Select(c => char.IsLetterOrDigit(c) && c < 128 ? c : '-').ToArray();
        var slug = string.Join('-', new string(chars).Split('-', StringSplitOptions.RemoveEmptyEntries));
        return slug.Length == 0 ? "hisobot" : slug[..Math.Min(slug.Length, 40)];
    }
}

/// <summary>Umumiy statistika keshi (Redis). Kesh ishlamasa, ma'lumot to'g'ridan-to'g'ri bazadan olinadi.</summary>
public interface IOverviewCache
{
    Task<OverviewDto> GetOrCreateAsync(Func<CancellationToken, Task<OverviewDto>> factory, CancellationToken ct = default);
}
