using EduCheck.Application.Common;
using EduCheck.Application.Common.Exceptions;
using EduCheck.Application.DTOs.Similarity;
using EduCheck.Application.Interfaces.Persistence;
using EduCheck.Application.Similarity;
using EduCheck.Domain.Entities;
using EduCheck.Domain.Enums;

namespace EduCheck.Application.Services;

public interface ISimilarityService
{
    Task<SimilarityReportDto> GetReportAsync(Guid assignmentId, decimal? minSimilarity, Actor actor, CancellationToken ct = default);
    Task<SimilarityComparisonDto> CompareAsync(Guid assignmentId, Guid firstSubmissionId, Guid secondSubmissionId, Actor actor,
        CancellationToken ct = default);
}

/// <summary>
/// Talabalar yechimlaridagi o'xshash kod qismlarini aniqlaydi (<see cref="CodeFingerprint"/>).
/// Natija faqat o'qituvchi tekshiruvi uchun signal: hech qanday avtomatik jazo yoki ball o'zgarishi yo'q,
/// talabaga ham ko'rsatilmaydi.
/// </summary>
public sealed class SimilarityService(
    IAssignmentRepository assignments,
    IStatisticsRepository stats,
    ISubmissionRepository submissions,
    TimeProvider time) : ISimilarityService
{
    public const decimal DefaultMinSimilarity = 60;
    public const decimal HighSimilarity = 85;
    public const int MaxPairs = 200;

    public async Task<SimilarityReportDto> GetReportAsync(Guid assignmentId, decimal? minSimilarity, Actor actor, CancellationToken ct = default)
    {
        var assignment = await GetAccessibleAssignmentAsync(assignmentId, actor, ct);
        var threshold = Math.Clamp(minSimilarity ?? DefaultMinSimilarity, 1, 100);
        var sources = await stats.ListLatestSourcesAsync(assignmentId, ct);

        var prepared = new List<(SubmissionSourceRow Row, HashSet<ulong> Hashes)>();
        var skipped = 0;
        foreach (var row in sources)
        {
            var tokens = CodeFingerprint.Tokenize(row.SourceCode, assignment.Language);
            if (tokens.Count < CodeFingerprint.MinTokens)
            {
                skipped++;
                continue;
            }

            prepared.Add((row, CodeFingerprint.Fingerprints(tokens).Select(f => f.Hash).ToHashSet()));
        }

        var pairs = new List<SimilarityPairDto>();
        for (var i = 0; i < prepared.Count; i++)
        {
            for (var j = i + 1; j < prepared.Count; j++)
            {
                var percent = ToPercent(CodeFingerprint.Similarity(prepared[i].Hashes, prepared[j].Hashes));
                if (percent < threshold)
                {
                    continue;
                }

                var common = prepared[i].Hashes.Count(prepared[j].Hashes.Contains);
                pairs.Add(new SimilarityPairDto(ToDto(prepared[i].Row), ToDto(prepared[j].Row), percent, common,
                    percent >= HighSimilarity ? SimilarityLevel.High : SimilarityLevel.Medium));
            }
        }

        var ordered = pairs.OrderByDescending(p => p.Similarity).ThenBy(p => p.First.FullName).ThenBy(p => p.Second.FullName)
            .Take(MaxPairs)
            .ToList();
        return new SimilarityReportDto(assignment.Id, assignment.Title, prepared.Count, skipped, threshold, ordered, time.GetUtcNow().UtcDateTime);
    }

    public async Task<SimilarityComparisonDto> CompareAsync(Guid assignmentId, Guid firstSubmissionId, Guid secondSubmissionId, Actor actor,
        CancellationToken ct = default)
    {
        var assignment = await GetAccessibleAssignmentAsync(assignmentId, actor, ct);
        var first = await LoadAsync(firstSubmissionId, assignmentId, ct);
        var second = await LoadAsync(secondSubmissionId, assignmentId, ct);

        var firstPrints = CodeFingerprint.Fingerprints(CodeFingerprint.Tokenize(first.SourceCode, assignment.Language));
        var secondPrints = CodeFingerprint.Fingerprints(CodeFingerprint.Tokenize(second.SourceCode, assignment.Language));
        var firstHashes = firstPrints.Select(f => f.Hash).ToHashSet();
        var secondHashes = secondPrints.Select(f => f.Hash).ToHashSet();
        var common = firstHashes.Where(secondHashes.Contains).ToHashSet();

        return new SimilarityComparisonDto(
            ToDto(first), ToDto(second), first.SourceCode, second.SourceCode,
            CodeFingerprint.MatchedLines(firstPrints, common).Select(r => new LineRangeDto(r.Start, r.End)).ToList(),
            CodeFingerprint.MatchedLines(secondPrints, common).Select(r => new LineRangeDto(r.Start, r.End)).ToList(),
            ToPercent(CodeFingerprint.Similarity(firstHashes, secondHashes)));
    }

    private async Task<Submission> LoadAsync(Guid submissionId, Guid assignmentId, CancellationToken ct)
    {
        var submission = await submissions.GetWithDetailsAsync(submissionId, ct);
        if (submission is null || submission.AssignmentId != assignmentId)
        {
            throw new NotFoundException("Urinish topilmadi.");
        }

        return submission;
    }

    private async Task<Assignment> GetAccessibleAssignmentAsync(Guid assignmentId, Actor actor, CancellationToken ct)
    {
        var assignment = await assignments.GetByIdAsync(assignmentId, ct) ?? throw new NotFoundException("Topshiriq topilmadi.");
        if (!actor.IsAdmin && (actor.Role != UserRole.Teacher || assignment.Subject?.TeacherId != actor.Id))
        {
            throw new ForbiddenException("Bu topshiriq yechimlarini solishtirishga ruxsatingiz yo'q.");
        }

        return assignment;
    }

    private static decimal ToPercent(double similarity) => Math.Round((decimal)similarity * 100, 1);

    private static SimilarityStudentDto ToDto(SubmissionSourceRow r) =>
        new(r.StudentId, r.FullName, r.SubmissionId, r.AttemptNumber, r.SubmittedAtUtc);

    private static SimilarityStudentDto ToDto(Submission s) =>
        new(s.StudentId, s.Student is { } u ? $"{u.LastName} {u.FirstName}" : string.Empty, s.Id, s.AttemptNumber, s.SubmittedAtUtc);
}
