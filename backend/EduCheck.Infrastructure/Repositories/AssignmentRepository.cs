using EduCheck.Application.DTOs.Assignments;
using EduCheck.Application.Interfaces.Persistence;
using EduCheck.Domain.Entities;
using EduCheck.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EduCheck.Infrastructure.Repositories;

public sealed class AssignmentRepository(ApplicationDbContext db) : IAssignmentRepository
{
    public Task<Assignment?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        db.Assignments
            .Include(a => a.Subject)
            .Include(a => a.AssignmentGroups)
            .FirstOrDefaultAsync(a => a.Id == id, ct);

    public Task<AssignmentDto?> GetDtoAsync(Guid id, CancellationToken ct = default) =>
        Project(db.Assignments.Where(a => a.Id == id)).FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<AssignmentDto>> ListAsync(AssignmentFilter filter, CancellationToken ct = default)
    {
        var query = db.Assignments.AsQueryable();
        if (filter.TeacherId is { } teacherId)
        {
            query = query.Where(a => a.Subject!.TeacherId == teacherId);
        }

        if (filter.SubjectId is { } subjectId)
        {
            query = query.Where(a => a.SubjectId == subjectId);
        }

        if (filter.Status is { } status)
        {
            query = query.Where(a => a.Status == status);
        }

        return await Project(query.OrderByDescending(a => a.DueAtUtc).ThenBy(a => a.Title)).ToListAsync(ct);
    }

    public Task<bool> HasSubmissionsAsync(Guid id, CancellationToken ct = default) =>
        db.Submissions.AnyAsync(s => s.AssignmentId == id, ct);

    public async Task<IReadOnlyList<TestCase>> ListTestCasesAsync(Guid assignmentId, CancellationToken ct = default) =>
        await db.TestCases
            .Where(t => t.AssignmentId == assignmentId)
            .OrderBy(t => t.OrderIndex).ThenBy(t => t.Id)
            .ToListAsync(ct);

    public Task<TestCase?> GetTestCaseAsync(Guid assignmentId, Guid testCaseId, CancellationToken ct = default) =>
        db.TestCases.FirstOrDefaultAsync(t => t.AssignmentId == assignmentId && t.Id == testCaseId, ct);

    public Task<int> CountTestCasesAsync(Guid assignmentId, CancellationToken ct = default) =>
        db.TestCases.CountAsync(t => t.AssignmentId == assignmentId, ct);

    public void Add(Assignment assignment) => db.Assignments.Add(assignment);

    public void Remove(Assignment assignment) => db.Assignments.Remove(assignment);

    public void AddGroupLink(AssignmentGroup link) => db.AssignmentGroups.Add(link);

    public void AddTestCase(TestCase testCase) => db.TestCases.Add(testCase);

    public void RemoveTestCase(TestCase testCase) => db.TestCases.Remove(testCase);

    private static IQueryable<AssignmentDto> Project(IQueryable<Assignment> query) => query.AsNoTracking().Select(a => new AssignmentDto(
        a.Id,
        a.SubjectId,
        a.Subject!.Name,
        a.Title,
        a.Description,
        a.Topic,
        a.Language,
        a.Difficulty,
        a.Status,
        a.PublishedAtUtc,
        a.DueAtUtc,
        a.MaxScore,
        a.MaxAttempts,
        a.TimeLimitMs,
        a.MemoryLimitKb,
        a.TestCases.Count,
        a.TestCases.Count(t => t.IsHidden),
        a.AssignmentGroups
            .OrderBy(g => g.Group!.Name)
            .Select(g => new AssignmentGroupDto(g.GroupId, g.Group!.Name, g.DueAtUtcOverride))
            .ToList(),
        a.CreatedAtUtc,
        a.UpdatedAtUtc));
}
