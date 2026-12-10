using EduCheck.Application.Common;
using EduCheck.Application.Common.Exceptions;
using EduCheck.Application.DTOs.Analytics;
using EduCheck.Application.Interfaces.Persistence;
using EduCheck.Domain.Enums;

namespace EduCheck.Application.Services;

public interface IAnalyticsService
{
    Task<AnalyticsDto> GetAsync(AnalyticsFilter filter, Actor actor, CancellationToken ct = default);
}

/// <summary>
/// Kengaytirilgan analitika. O'qituvchi faqat o'z fanlaridagi topshiriqlarni, administrator hammasini ko'radi.
/// Hisob-kitob xotirada bajariladi: repozitoriy faqat xom qatorlarni qaytaradi.
/// </summary>
public sealed class AnalyticsService(IStatisticsRepository stats, IGroupRepository groups, TimeProvider time) : IAnalyticsService
{
    /// <summary>Eng qiyin testlar ro'yxatining uzunligi.</summary>
    public const int HardestTestsLimit = 10;

    public async Task<AnalyticsDto> GetAsync(AnalyticsFilter filter, Actor actor, CancellationToken ct = default)
    {
        if (!actor.IsAdmin && actor.Role != UserRole.Teacher)
        {
            throw new ForbiddenException("Analitikani faqat o'qituvchi va administrator ko'radi.");
        }

        if (filter.GroupId is { } gid && await groups.GetDtoAsync(gid, ct) is null)
        {
            throw new NotFoundException("Guruh topilmadi.");
        }

        var list = await stats.ListAnalyticsAssignmentsAsync(actor.IsAdmin ? null : actor.Id, filter.SubjectId, filter.GroupId, ct);
        var ids = list.Select(a => a.Id).ToList();
        var links = (await stats.ListAssignmentGroupStudentsAsync(ids, ct))
            .Where(l => filter.GroupId is null || l.GroupId == filter.GroupId)
            .ToList();
        var allowedStudents = filter.GroupId is null ? null : links.Select(l => l.StudentId).ToHashSet();

        var rows = ids.Count == 0 ? [] : (await stats.ListSubmissionScoresAsync(ids, ct))
            .Where(r => allowedStudents is null || allowedStudents.Contains(r.StudentId))
            .ToList();

        // Har bir (talaba, topshiriq) uchun eng yuqori ballli urinish.
        var best = rows.GroupBy(r => (r.StudentId, r.AssignmentId))
            .ToDictionary(
                g => g.Key,
                g => g.OrderByDescending(r => r.FinalScore.HasValue).ThenByDescending(r => r.FinalScore).ThenByDescending(r => r.AttemptNumber).First());
        var results = await stats.ListLatestResultsAsync(best.Values.Select(b => b.Id).ToList(), ct);
        var resultsBySubmission = results.ToLookup(r => r.SubmissionId);
        var assignmentOf = best.Values.ToDictionary(b => b.Id, b => b.AssignmentId);
        var maxScore = list.ToDictionary(a => a.Id, a => a.MaxScore);
        var attemptsByAssignment = rows.ToLookup(r => r.AssignmentId);

        decimal? PercentOf(SubmissionScoreRow r) =>
            r.FinalScore is { } s && maxScore.TryGetValue(r.AssignmentId, out var max) && max > 0 ? s * 100 / max : null;

        var bestByAssignment = best.Values.ToLookup(b => b.AssignmentId);
        var assignedByAssignment = links.GroupBy(l => l.AssignmentId).ToDictionary(g => g.Key, g => g.Select(l => l.StudentId).ToHashSet());

        // --- Topshiriqlar qiyinligi ---
        var assignmentDtos = list.Select(a =>
            {
                var bests = bestByAssignment[a.Id].ToList();
                var percents = bests.Select(PercentOf).Where(p => p.HasValue).Select(p => p!.Value).ToList();
                var average = percents.Count == 0 ? (decimal?)null : Round(percents.Average());
                var attempts = attemptsByAssignment[a.Id].ToList();
                var students = attempts.Select(x => x.StudentId).Distinct().Count();
                return new AssignmentDifficultyDto(
                    a.Id, a.Title, a.SubjectName, a.Topic, a.Difficulty, ActualDifficulty(average),
                    assignedByAssignment.TryGetValue(a.Id, out var assigned) ? assigned.Count : 0,
                    bests.Count,
                    average,
                    percents.Count == 0 ? null : Round(percents.Count(p => p >= 100) * 100m / percents.Count),
                    students == 0 ? 0 : Round((decimal)attempts.Count / students));
            })
            .OrderBy(a => a.AveragePercent ?? decimal.MaxValue).ThenBy(a => a.Title)
            .ToList();

        // --- Mavzular ---
        var topics = list.GroupBy(a => NormalizeTopic(a.Topic), StringComparer.OrdinalIgnoreCase)
            .Select(g =>
            {
                var assignmentIds = g.Select(a => a.Id).ToHashSet();
                var bests = best.Values.Where(b => assignmentIds.Contains(b.AssignmentId)).ToList();
                var percents = bests.Select(PercentOf).Where(p => p.HasValue).Select(p => p!.Value).ToList();
                var topicResults = bests.SelectMany(b => resultsBySubmission[b.Id]).ToList();
                var failed = topicResults.Where(r => r.Status != TestResultStatus.Passed).ToList();
                return new TopicAnalyticsDto(
                    g.Key,
                    assignmentIds.Count,
                    bests.Count,
                    percents.Count == 0 ? null : Round(percents.Average()),
                    failed.Count,
                    topicResults.Count == 0 ? 0 : Round(failed.Count * 100m / topicResults.Count),
                    MostCommon(failed));
            })
            .OrderBy(t => t.AveragePercent ?? decimal.MaxValue).ThenByDescending(t => t.FailedTestRate).ThenBy(t => t.Topic)
            .ToList();

        // --- Eng qiyin testlar ---
        var titles = list.ToDictionary(a => a.Id, a => a.Title);
        var hardest = results
            .Where(r => assignmentOf.ContainsKey(r.SubmissionId))
            .GroupBy(r => (AssignmentId: assignmentOf[r.SubmissionId], r.TestCaseId, r.OrderIndex, r.IsHidden))
            .Select(g =>
            {
                var passed = g.Count(r => r.Status == TestResultStatus.Passed);
                return new TestDifficultyDto(g.Key.AssignmentId, titles[g.Key.AssignmentId], g.Key.OrderIndex, g.Key.IsHidden,
                    g.Count(), passed, Round(passed * 100m / g.Count()), MostCommon(g.Where(r => r.Status != TestResultStatus.Passed)));
            })
            .Where(t => t.Passed < t.Attempts)
            .OrderBy(t => t.PassRate).ThenByDescending(t => t.Attempts).ThenBy(t => t.AssignmentTitle).ThenBy(t => t.OrderIndex)
            .Take(HardestTestsLimit)
            .ToList();

        // --- Guruhlar ---
        var groupDtos = links.GroupBy(l => (l.GroupId, l.GroupName))
            .Select(g =>
            {
                var students = g.Select(l => l.StudentId).ToHashSet();
                var pairs = g.Select(l => (l.StudentId, l.AssignmentId)).Distinct().ToList();
                var done = pairs.Where(best.ContainsKey).Select(p => best[p]).ToList();
                var percents = done.Select(PercentOf).Where(p => p.HasValue).Select(p => p!.Value).ToList();
                return new GroupAnalyticsDto(
                    g.Key.GroupId, g.Key.GroupName, students.Count, g.Select(l => l.AssignmentId).Distinct().Count(),
                    percents.Count == 0 ? null : Round(percents.Average()),
                    pairs.Count == 0 ? 0 : Round(done.Count * 100m / pairs.Count),
                    percents.Count(p => p >= 100));
            })
            .OrderByDescending(g => g.AveragePercent ?? -1).ThenBy(g => g.GroupName)
            .ToList();

        // --- Umumiy ---
        var allPairs = links.Select(l => (l.StudentId, l.AssignmentId)).Distinct().ToList();
        var allPercents = best.Values.Select(PercentOf).Where(p => p.HasValue).Select(p => p!.Value).ToList();
        var summary = new AnalyticsSummaryDto(
            list.Count,
            links.Select(l => l.StudentId).Distinct().Count(),
            rows.Count,
            allPercents.Count == 0 ? null : Round(allPercents.Average()),
            allPairs.Count == 0 ? 0 : Round(allPairs.Count(best.ContainsKey) * 100m / allPairs.Count));

        return new AnalyticsDto(summary, topics, assignmentDtos, hardest, groupDtos, time.GetUtcNow().UtcDateTime);
    }

    /// <summary>Natijalardan kelib chiqqan qiyinlik: o'rtacha ≥ 75% oson, ≥ 50% o'rta, aks holda qiyin.</summary>
    public static AssignmentDifficulty? ActualDifficulty(decimal? averagePercent) => averagePercent switch
    {
        null => null,
        >= 75 => AssignmentDifficulty.Easy,
        >= 50 => AssignmentDifficulty.Medium,
        _ => AssignmentDifficulty.Hard
    };

    private static string? NormalizeTopic(string? topic) => string.IsNullOrWhiteSpace(topic) ? null : topic.Trim();

    private static TestResultStatus? MostCommon(IEnumerable<TestResultRow> failed) =>
        failed.GroupBy(r => r.Status).OrderByDescending(g => g.Count()).ThenBy(g => g.Key).Select(g => (TestResultStatus?)g.Key).FirstOrDefault();

    private static decimal Round(decimal value) => Math.Round(value, 1);
}
