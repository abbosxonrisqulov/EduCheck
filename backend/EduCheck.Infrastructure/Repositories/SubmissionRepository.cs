using EduCheck.Application.DTOs.Submissions;
using EduCheck.Application.Interfaces.Persistence;
using EduCheck.Domain.Entities;
using EduCheck.Domain.Enums;
using EduCheck.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EduCheck.Infrastructure.Repositories;

public sealed class SubmissionRepository(ApplicationDbContext db) : ISubmissionRepository
{
    public async Task<IReadOnlyList<StudentAssignmentDto>> ListStudentAssignmentsAsync(Guid studentId, CancellationToken ct = default) =>
        await ProjectForStudent(
                VisibleTo(studentId).OrderBy(a => a.Status == AssignmentStatus.Closed).ThenBy(a => a.DueAtUtc),
                studentId)
            .ToListAsync(ct);

    public Task<StudentAssignmentDto?> GetStudentAssignmentAsync(Guid assignmentId, Guid studentId, CancellationToken ct = default) =>
        ProjectForStudent(VisibleTo(studentId).Where(a => a.Id == assignmentId), studentId).FirstOrDefaultAsync(ct);

    public Task<int> CountAttemptsAsync(Guid assignmentId, Guid studentId, CancellationToken ct = default) =>
        db.Submissions.CountAsync(s => s.AssignmentId == assignmentId && s.StudentId == studentId, ct);

    public Task<DateTime?> GetLastSubmittedAtAsync(Guid studentId, CancellationToken ct = default) =>
        db.Submissions.Where(s => s.StudentId == studentId).MaxAsync(s => (DateTime?)s.SubmittedAtUtc, ct);

    public async Task<IReadOnlyList<SubmissionSummaryDto>> ListForStudentAsync(Guid assignmentId, Guid studentId, CancellationToken ct = default) =>
        await db.Submissions.AsNoTracking()
            .Where(s => s.AssignmentId == assignmentId && s.StudentId == studentId)
            .OrderByDescending(s => s.AttemptNumber)
            .Select(s => new SubmissionSummaryDto(
                s.Id, s.AssignmentId, s.AttemptNumber, s.Language, s.Status, s.SubmittedAtUtc, s.IsLate,
                s.Grade == null ? null : s.Grade.OverrideScore ?? s.Grade.AutoScore,
                s.Grade == null ? null : s.Grade.MaxScore,
                s.Grade == null ? null : s.Grade.PassedTests,
                s.Grade == null ? null : s.Grade.TotalTests))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<TeacherSubmissionDto>> ListForAssignmentAsync(Guid assignmentId, CancellationToken ct = default) =>
        await db.Submissions.AsNoTracking()
            .Where(s => s.AssignmentId == assignmentId)
            .OrderByDescending(s => s.SubmittedAtUtc)
            .Select(s => new TeacherSubmissionDto(
                s.Id, s.StudentId,
                s.Student!.LastName + " " + s.Student.FirstName,
                s.Student.Email,
                s.AttemptNumber, s.Status, s.SubmittedAtUtc, s.IsLate,
                s.Grade == null ? null : s.Grade.OverrideScore ?? s.Grade.AutoScore,
                s.Grade == null ? null : s.Grade.PassedTests,
                s.Grade == null ? null : s.Grade.TotalTests))
            .ToListAsync(ct);

    public Task<Submission?> GetWithDetailsAsync(Guid id, CancellationToken ct = default) =>
        db.Submissions
            .Include(s => s.Assignment!).ThenInclude(a => a.Subject)
            .Include(s => s.Student)
            .Include(s => s.Grade)
            .Include(s => s.ExecutionJobs).ThenInclude(j => j.Results).ThenInclude(r => r.TestCase)
            .AsSplitQuery()
            .FirstOrDefaultAsync(s => s.Id == id, ct);

    public void Add(Submission submission) => db.Submissions.Add(submission);

    public void AddJob(ExecutionJob job) => db.ExecutionJobs.Add(job);

    private IQueryable<Assignment> VisibleTo(Guid studentId) =>
        db.Assignments.AsNoTracking().Where(a =>
            (a.Status == AssignmentStatus.Published || a.Status == AssignmentStatus.Closed) &&
            a.AssignmentGroups.Any(ag => ag.Group!.Members.Any(m => m.UserId == studentId)));

    private IQueryable<StudentAssignmentDto> ProjectForStudent(IQueryable<Assignment> query, Guid studentId) =>
        query.Select(a => new StudentAssignmentDto(
            a.Id,
            a.SubjectId,
            a.Subject!.Name,
            a.Title,
            a.Language,
            a.Difficulty,
            a.Status,
            // Talaba bir nechta guruhda bo'lsa, eng kech muddat amal qiladi.
            a.AssignmentGroups
                .Where(ag => ag.Group!.Members.Any(m => m.UserId == studentId))
                .Max(ag => ag.DueAtUtcOverride ?? a.DueAtUtc),
            a.MaxScore,
            a.MaxAttempts,
            a.Submissions.Count(s => s.StudentId == studentId),
            a.Submissions
                .Where(s => s.StudentId == studentId && s.Grade != null)
                .Max(s => (decimal?)(s.Grade!.OverrideScore ?? s.Grade.AutoScore)),
            a.Submissions
                .Where(s => s.StudentId == studentId)
                .OrderByDescending(s => s.AttemptNumber)
                .Select(s => (SubmissionStatus?)s.Status)
                .FirstOrDefault(),
            a.Submissions
                .Where(s => s.StudentId == studentId)
                .Max(s => (DateTime?)s.SubmittedAtUtc)));
}
