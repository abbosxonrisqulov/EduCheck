using EduCheck.Application.DTOs.Statistics;
using EduCheck.Application.Interfaces.Persistence;
using EduCheck.Domain.Enums;
using EduCheck.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EduCheck.Infrastructure.Repositories;

public sealed class StatisticsRepository(ApplicationDbContext db) : IStatisticsRepository
{
    public async Task<IReadOnlyList<StudentInfo>> ListAssignedStudentsAsync(Guid assignmentId, CancellationToken ct = default)
    {
        var rows = await (
                from ag in db.AssignmentGroups.AsNoTracking()
                where ag.AssignmentId == assignmentId
                from m in ag.Group!.Members
                where m.User!.RoleId == UserRole.Student
                select new { m.UserId, m.User!.FirstName, m.User.LastName, m.User.Email, Group = ag.Group!.Name })
            .ToListAsync(ct);
        return Merge(rows.Select(r => (r.UserId, r.FirstName, r.LastName, r.Email, r.Group)));
    }

    public async Task<IReadOnlyList<StudentInfo>> ListGroupStudentsAsync(Guid groupId, CancellationToken ct = default)
    {
        var rows = await db.GroupMembers.AsNoTracking()
            .Where(m => m.GroupId == groupId && m.User!.RoleId == UserRole.Student)
            .Select(m => new { m.UserId, m.User!.FirstName, m.User.LastName, m.User.Email, Group = m.Group!.Name })
            .ToListAsync(ct);
        return Merge(rows.Select(r => (r.UserId, r.FirstName, r.LastName, r.Email, r.Group)));
    }

    public async Task<IReadOnlyList<SubmissionScoreRow>> ListSubmissionScoresAsync(IReadOnlyCollection<Guid> assignmentIds, CancellationToken ct = default) =>
        await db.Submissions.AsNoTracking()
            .Where(s => assignmentIds.Contains(s.AssignmentId))
            .Select(s => new SubmissionScoreRow(
                s.Id, s.StudentId, s.AssignmentId, s.AttemptNumber, s.SubmittedAtUtc, s.IsLate, s.Status,
                s.Grade == null ? null : (decimal?)(s.Grade.OverrideScore ?? s.Grade.AutoScore)))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<TestResultRow>> ListLatestResultsAsync(IReadOnlyCollection<Guid> submissionIds, CancellationToken ct = default)
    {
        if (submissionIds.Count == 0)
        {
            return [];
        }

        var jobs = await db.ExecutionJobs.AsNoTracking()
            .Where(j => submissionIds.Contains(j.SubmissionId) && j.Status == ExecutionJobStatus.Completed)
            .Select(j => new { j.Id, j.SubmissionId, j.CreatedAtUtc })
            .ToListAsync(ct);
        var latest = jobs.GroupBy(j => j.SubmissionId)
            .Select(g => g.OrderByDescending(j => j.CreatedAtUtc).First().Id)
            .ToList();

        return await db.ExecutionResults.AsNoTracking()
            .Where(r => latest.Contains(r.ExecutionJobId))
            .Select(r => new TestResultRow(r.ExecutionJob!.SubmissionId, r.TestCase!.OrderIndex, r.TestCase.IsHidden, r.Status, r.TestCaseId))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<RatingAssignmentDto>> ListGroupAssignmentsAsync(Guid groupId, Guid? teacherId, Guid? subjectId, CancellationToken ct = default)
    {
        var rows = await db.AssignmentGroups.AsNoTracking()
            .Where(ag => ag.GroupId == groupId &&
                         (ag.Assignment!.Status == AssignmentStatus.Published || ag.Assignment.Status == AssignmentStatus.Closed) &&
                         (teacherId == null || ag.Assignment.Subject!.TeacherId == teacherId) &&
                         (subjectId == null || ag.Assignment.SubjectId == subjectId))
            .OrderBy(ag => ag.Assignment!.DueAtUtc).ThenBy(ag => ag.AssignmentId)
            .Select(ag => new { ag.Assignment!.Id, ag.Assignment.Title, Subject = ag.Assignment.Subject!.Name, ag.Assignment.MaxScore })
            .ToListAsync(ct);
        return rows.Select(r => new RatingAssignmentDto(r.Id, r.Title, r.Subject, r.MaxScore)).ToList();
    }

    public async Task<IReadOnlyList<GroupInfo>> ListStudentGroupsAsync(Guid studentId, CancellationToken ct = default) =>
        await db.GroupMembers.AsNoTracking()
            .Where(m => m.UserId == studentId)
            .OrderBy(m => m.Group!.Name)
            .Select(m => new GroupInfo(m.GroupId, m.Group!.Name))
            .ToListAsync(ct);

    public async Task<OverviewDto> GetOverviewAsync(DateTime nowUtc, CancellationToken ct = default)
    {
        var weekAgo = nowUtc.AddDays(-7);
        var since = DateTime.SpecifyKind(nowUtc.Date.AddDays(-13), DateTimeKind.Utc);

        var students = await db.Users.CountAsync(u => u.RoleId == UserRole.Student && u.IsActive, ct);
        var teachers = await db.Users.CountAsync(u => u.RoleId == UserRole.Teacher && u.IsActive, ct);
        var subjects = await db.Subjects.CountAsync(ct);
        var groups = await db.Groups.CountAsync(ct);
        var published = await db.Assignments.CountAsync(a => a.Status == AssignmentStatus.Published, ct);
        var submissions = await db.Submissions.CountAsync(ct);
        var lastWeek = await db.Submissions.CountAsync(s => s.SubmittedAtUtc >= weekAgo, ct);
        var queue = await db.ExecutionJobs.CountAsync(j => j.Status == ExecutionJobStatus.Queued || j.Status == ExecutionJobStatus.Running, ct);
        var ai = await db.AiFeedback.CountAsync(f => f.CreatedAtUtc >= weekAgo, ct);
        var average = await db.Grades.Where(g => g.MaxScore > 0)
            .AverageAsync(g => (decimal?)((g.OverrideScore ?? g.AutoScore) * 100 / g.MaxScore), ct);

        var recent = await db.Submissions.AsNoTracking()
            .Where(s => s.SubmittedAtUtc >= since)
            .Select(s => s.SubmittedAtUtc)
            .ToListAsync(ct);
        var perDay = Enumerable.Range(0, 14)
            .Select(i => DateOnly.FromDateTime(since.AddDays(i)))
            .Select(d => new DailyCountDto(d, recent.Count(t => DateOnly.FromDateTime(t) == d)))
            .ToList();

        return new OverviewDto(students, teachers, subjects, groups, published, submissions, lastWeek, queue, ai,
            average is { } avg ? Math.Round(avg, 1) : null, perDay, nowUtc);
    }

    public async Task<IReadOnlyList<AnalyticsAssignmentRow>> ListAnalyticsAssignmentsAsync(Guid? teacherId, Guid? subjectId, Guid? groupId,
        CancellationToken ct = default) =>
        await db.Assignments.AsNoTracking()
            .Where(a => (a.Status == AssignmentStatus.Published || a.Status == AssignmentStatus.Closed) &&
                        (teacherId == null || a.Subject!.TeacherId == teacherId) &&
                        (subjectId == null || a.SubjectId == subjectId) &&
                        (groupId == null || a.AssignmentGroups.Any(g => g.GroupId == groupId)))
            .OrderBy(a => a.DueAtUtc).ThenBy(a => a.Id)
            .Select(a => new AnalyticsAssignmentRow(a.Id, a.Title, a.Subject!.Name, a.Topic, a.Difficulty, a.MaxScore, a.DueAtUtc))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<AssignmentGroupStudentRow>> ListAssignmentGroupStudentsAsync(IReadOnlyCollection<Guid> assignmentIds,
        CancellationToken ct = default)
    {
        if (assignmentIds.Count == 0)
        {
            return [];
        }

        return await (
                from ag in db.AssignmentGroups.AsNoTracking()
                where assignmentIds.Contains(ag.AssignmentId)
                from m in ag.Group!.Members
                where m.User!.RoleId == UserRole.Student
                select new AssignmentGroupStudentRow(ag.AssignmentId, ag.GroupId, ag.Group!.Name, m.UserId))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<SubmissionSourceRow>> ListLatestSourcesAsync(Guid assignmentId, CancellationToken ct = default)
    {
        // Avval yengil so'rov (manba kodisiz), keyin faqat oxirgi urinishlarning kodi yuklanadi.
        var attempts = await db.Submissions.AsNoTracking()
            .Where(s => s.AssignmentId == assignmentId)
            .Select(s => new { s.Id, s.StudentId, s.AttemptNumber, s.SubmittedAtUtc })
            .ToListAsync(ct);
        var latestIds = attempts.GroupBy(a => a.StudentId)
            .Select(g => g.OrderByDescending(a => a.AttemptNumber).ThenByDescending(a => a.SubmittedAtUtc).First().Id)
            .ToList();
        if (latestIds.Count == 0)
        {
            return [];
        }

        var rows = await db.Submissions.AsNoTracking()
            .Where(s => latestIds.Contains(s.Id))
            .Select(s => new SubmissionSourceRow(s.Id, s.StudentId, s.Student!.FirstName, s.Student.LastName, s.AttemptNumber,
                s.SubmittedAtUtc, s.SourceCode))
            .ToListAsync(ct);
        return rows.OrderBy(r => r.LastName).ThenBy(r => r.FirstName).ThenBy(r => r.StudentId).ToList();
    }

    public async Task<IReadOnlyList<SubmissionScoreRow>> ListStudentScoresAsync(Guid studentId, CancellationToken ct = default) =>
        await db.Submissions.AsNoTracking()
            .Where(s => s.StudentId == studentId)
            .Select(s => new SubmissionScoreRow(
                s.Id, s.StudentId, s.AssignmentId, s.AttemptNumber, s.SubmittedAtUtc, s.IsLate, s.Status,
                s.Grade == null ? null : (decimal?)(s.Grade.OverrideScore ?? s.Grade.AutoScore)))
            .ToListAsync(ct);

    private static List<StudentInfo> Merge(IEnumerable<(Guid Id, string FirstName, string LastName, string Email, string Group)> rows) =>
        rows.GroupBy(r => r.Id)
            .Select(g => new StudentInfo(g.Key, g.First().FirstName, g.First().LastName, g.First().Email,
                string.Join(", ", g.Select(r => r.Group).Distinct().Order())))
            .OrderBy(s => s.LastName).ThenBy(s => s.FirstName)
            .ToList();
}
