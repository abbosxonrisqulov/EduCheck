using EduCheck.Application.Interfaces.Persistence;
using EduCheck.Domain.Entities;
using EduCheck.Domain.Enums;
using EduCheck.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EduCheck.Infrastructure.Repositories;

public sealed class AiFeedbackRepository(ApplicationDbContext db) : IAiFeedbackRepository
{
    public async Task<IReadOnlyList<AiFeedback>> ListForSubmissionAsync(Guid submissionId, CancellationToken ct = default) =>
        await db.AiFeedback.AsNoTracking()
            .Where(f => f.SubmissionId == submissionId)
            .OrderByDescending(f => f.CreatedAtUtc)
            .ToListAsync(ct);

    public Task<int> CountForSubmissionAsync(Guid submissionId, CancellationToken ct = default) =>
        db.AiFeedback.CountAsync(f => f.SubmissionId == submissionId, ct);

    public Task<int> CountRequestedSinceAsync(Guid userId, DateTime sinceUtc, CancellationToken ct = default) =>
        db.AiFeedback.CountAsync(f => f.RequestedById == userId && f.CreatedAtUtc >= sinceUtc, ct);

    public async Task<Guid?> ClaimNextAsync(DateTime nowUtc, CancellationToken ct = default)
    {
        if (db.Database.IsNpgsql())
        {
            var ids = await db.Database.SqlQuery<Guid>($"""
                UPDATE ai_feedback SET status = 'Running', started_at_utc = {nowUtc}, updated_at_utc = {nowUtc}
                WHERE id = (
                    SELECT id FROM ai_feedback
                    WHERE status = 'Pending'
                    ORDER BY created_at_utc
                    FOR UPDATE SKIP LOCKED
                    LIMIT 1)
                RETURNING id AS "Value"
                """).ToListAsync(ct);
            return ids.Count == 0 ? null : ids[0];
        }

        var feedback = await db.AiFeedback.Where(f => f.Status == AiFeedbackStatus.Pending)
            .OrderBy(f => f.CreatedAtUtc).FirstOrDefaultAsync(ct);
        if (feedback is null)
        {
            return null;
        }

        feedback.Status = AiFeedbackStatus.Running;
        feedback.StartedAtUtc = nowUtc;
        await db.SaveChangesAsync(ct);
        return feedback.Id;
    }

    public Task<AiFeedback?> GetForProcessingAsync(Guid id, CancellationToken ct = default) =>
        db.AiFeedback
            .Include(f => f.Submission!).ThenInclude(s => s.Assignment)
            .Include(f => f.Submission!).ThenInclude(s => s.ExecutionJobs).ThenInclude(j => j.Results).ThenInclude(r => r.TestCase)
            .AsSplitQuery()
            .FirstOrDefaultAsync(f => f.Id == id, ct);

    public async Task<int> RequeueStaleAsync(DateTime startedBeforeUtc, CancellationToken ct = default)
    {
        var stale = await db.AiFeedback
            .Where(f => f.Status == AiFeedbackStatus.Running && f.StartedAtUtc < startedBeforeUtc)
            .ToListAsync(ct);
        foreach (var feedback in stale)
        {
            feedback.Status = AiFeedbackStatus.Pending;
            feedback.StartedAtUtc = null;
        }

        await db.SaveChangesAsync(ct);
        return stale.Count;
    }

    public void Add(AiFeedback feedback) => db.AiFeedback.Add(feedback);
}
