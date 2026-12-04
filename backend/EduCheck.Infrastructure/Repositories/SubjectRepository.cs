using EduCheck.Application.DTOs.Subjects;
using EduCheck.Application.Interfaces.Persistence;
using EduCheck.Domain.Entities;
using EduCheck.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EduCheck.Infrastructure.Repositories;

public sealed class SubjectRepository(ApplicationDbContext db) : ISubjectRepository
{
    public Task<Subject?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        db.Subjects.FirstOrDefaultAsync(s => s.Id == id, ct);

    public Task<SubjectDto?> GetDtoAsync(Guid id, CancellationToken ct = default) =>
        Project(db.Subjects.Where(s => s.Id == id)).FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<SubjectDto>> ListAsync(Guid? teacherId, CancellationToken ct = default)
    {
        var query = db.Subjects.AsQueryable();
        if (teacherId is { } id)
        {
            query = query.Where(s => s.TeacherId == id);
        }

        return await Project(query.OrderBy(s => s.Name).ThenBy(s => s.Code)).ToListAsync(ct);
    }

    public Task<bool> CodeExistsAsync(string code, Guid? exceptId, CancellationToken ct = default) =>
        db.Subjects.AnyAsync(s => s.Code == code && s.Id != exceptId, ct);

    public Task<bool> HasAssignmentsAsync(Guid id, CancellationToken ct = default) =>
        db.Assignments.AnyAsync(a => a.SubjectId == id, ct);

    public void Add(Subject subject) => db.Subjects.Add(subject);

    public void Remove(Subject subject) => db.Subjects.Remove(subject);

    private static IQueryable<SubjectDto> Project(IQueryable<Subject> query) => query.AsNoTracking().Select(s => new SubjectDto(
        s.Id,
        s.Name,
        s.Code,
        s.Description,
        s.TeacherId,
        s.Teacher!.FirstName + " " + s.Teacher.LastName,
        s.Assignments.Count,
        s.CreatedAtUtc));
}
