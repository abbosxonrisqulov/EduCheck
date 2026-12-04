using EduCheck.Application.DTOs.Groups;
using EduCheck.Application.Interfaces.Persistence;
using EduCheck.Domain.Entities;
using EduCheck.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EduCheck.Infrastructure.Repositories;

public sealed class GroupRepository(ApplicationDbContext db) : IGroupRepository
{
    public Task<Group?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        db.Groups.FirstOrDefaultAsync(g => g.Id == id, ct);

    public Task<GroupDto?> GetDtoAsync(Guid id, CancellationToken ct = default) =>
        Project(db.Groups.Where(g => g.Id == id)).FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<GroupDto>> ListAsync(CancellationToken ct = default) =>
        await Project(db.Groups.OrderBy(g => g.Name)).ToListAsync(ct);

    public async Task<IReadOnlyList<GroupMemberDto>> ListMembersAsync(Guid groupId, CancellationToken ct = default) =>
        await db.GroupMembers.AsNoTracking()
            .Where(m => m.GroupId == groupId)
            .OrderBy(m => m.User!.LastName).ThenBy(m => m.User!.FirstName)
            .Select(m => new GroupMemberDto(m.UserId, m.User!.Email, m.User.FirstName, m.User.LastName, m.JoinedAtUtc))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Guid>> GetMemberUserIdsAsync(Guid groupId, CancellationToken ct = default) =>
        await db.GroupMembers.Where(m => m.GroupId == groupId).Select(m => m.UserId).ToListAsync(ct);

    public Task<GroupMember?> GetMemberAsync(Guid groupId, Guid userId, CancellationToken ct = default) =>
        db.GroupMembers.FirstOrDefaultAsync(m => m.GroupId == groupId && m.UserId == userId, ct);

    public Task<bool> NameExistsAsync(string name, Guid? exceptId, CancellationToken ct = default) =>
        db.Groups.AnyAsync(g => g.Name.ToUpper() == name.ToUpper() && g.Id != exceptId, ct);

    public async Task<IReadOnlyList<Guid>> GetExistingIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default) =>
        await db.Groups.Where(g => ids.Contains(g.Id)).Select(g => g.Id).ToListAsync(ct);

    public void Add(Group group) => db.Groups.Add(group);

    public void Remove(Group group) => db.Groups.Remove(group);

    public void AddMember(GroupMember member) => db.GroupMembers.Add(member);

    public void RemoveMember(GroupMember member) => db.GroupMembers.Remove(member);

    private static IQueryable<GroupDto> Project(IQueryable<Group> query) => query.AsNoTracking().Select(g => new GroupDto(
        g.Id,
        g.Name,
        g.Description,
        g.AcademicYear,
        g.CuratorId,
        g.Curator == null ? null : g.Curator.FirstName + " " + g.Curator.LastName,
        g.Members.Count,
        g.CreatedAtUtc));
}
