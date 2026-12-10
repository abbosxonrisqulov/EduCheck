using EduCheck.Application.Interfaces.Persistence;
using EduCheck.Domain.Entities;
using EduCheck.Domain.Enums;
using EduCheck.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EduCheck.Infrastructure.Repositories;

public sealed class ExecutionJobRepository(ApplicationDbContext db) : IExecutionJobRepository
{
    public async Task<Guid?> ClaimNextAsync(DateTime nowUtc, CancellationToken ct = default)
    {
        if (db.Database.IsNpgsql())
        {
            // FOR UPDATE SKIP LOCKED: bir nechta ishlovchi (yoki API nusxasi) bitta vazifani ikki marta olmaydi.
            var ids = await db.Database.SqlQuery<Guid>($"""
                UPDATE execution_jobs SET status = 'Running', started_at_utc = {nowUtc}, updated_at_utc = {nowUtc}
                WHERE id = (
                    SELECT id FROM execution_jobs
                    WHERE status = 'Queued'
                    ORDER BY created_at_utc
                    FOR UPDATE SKIP LOCKED
                    LIMIT 1)
                RETURNING id AS "Value"
                """).ToListAsync(ct);
            return ids.Count == 0 ? null : ids[0];
        }

        // Testlardagi InMemory baza uchun (bitta jarayon).
        var job = await db.ExecutionJobs.Where(j => j.Status == ExecutionJobStatus.Queued)
            .OrderBy(j => j.CreatedAtUtc).FirstOrDefaultAsync(ct);
        if (job is null)
        {
            return null;
        }

        job.Status = ExecutionJobStatus.Running;
        job.StartedAtUtc = nowUtc;
        await db.SaveChangesAsync(ct);
        return job.Id;
    }

    public Task<ExecutionJob?> GetForProcessingAsync(Guid jobId, CancellationToken ct = default) =>
        db.ExecutionJobs
            .Include(j => j.Submission!).ThenInclude(s => s.Assignment!).ThenInclude(a => a.TestCases)
            .Include(j => j.Submission!).ThenInclude(s => s.Grade)
            .AsSplitQuery()
            .FirstOrDefaultAsync(j => j.Id == jobId, ct);

    public async Task<int> RequeueStaleAsync(DateTime startedBeforeUtc, CancellationToken ct = default)
    {
        var stale = await db.ExecutionJobs
            .Where(j => j.Status == ExecutionJobStatus.Running && (j.StartedAtUtc == null || j.StartedAtUtc < startedBeforeUtc))
            .ToListAsync(ct);
        foreach (var job in stale)
        {
            job.Status = ExecutionJobStatus.Queued;
            job.StartedAtUtc = null;
        }

        await db.SaveChangesAsync(ct);
        return stale.Count;
    }

    public void AddResult(ExecutionResult result) => db.ExecutionResults.Add(result);

    public void AddGrade(Grade grade) => db.Grades.Add(grade);
}
