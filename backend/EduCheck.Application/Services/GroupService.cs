using EduCheck.Application.Common;
using EduCheck.Application.Common.Exceptions;
using EduCheck.Application.DTOs.Groups;
using EduCheck.Application.Interfaces.Persistence;
using EduCheck.Domain.Entities;
using EduCheck.Domain.Enums;

namespace EduCheck.Application.Services;

public interface IGroupService
{
    Task<IReadOnlyList<GroupDto>> ListAsync(CancellationToken ct = default);
    Task<GroupDetailsDto> GetAsync(Guid id, CancellationToken ct = default);
    Task<GroupDto> CreateAsync(SaveGroupRequest request, Actor actor, CancellationToken ct = default);
    Task<GroupDto> UpdateAsync(Guid id, SaveGroupRequest request, Actor actor, CancellationToken ct = default);
    Task DeleteAsync(Guid id, Actor actor, CancellationToken ct = default);
    Task<GroupDetailsDto> AddMembersAsync(Guid id, IReadOnlyList<Guid> studentIds, Actor actor, CancellationToken ct = default);
    Task RemoveMemberAsync(Guid id, Guid userId, Actor actor, CancellationToken ct = default);
}

/// <summary>
/// O'quv guruhlari. Barcha o'qituvchilar guruhlarni ko'radi (topshiriq berish uchun),
/// lekin guruhni va uning a'zolarini faqat kuratori yoki Admin o'zgartiradi.
/// </summary>
public sealed class GroupService(
    IGroupRepository groups,
    IUserRepository users,
    IActivityLogRepository activityLogs,
    IUnitOfWork unitOfWork) : IGroupService
{
    public Task<IReadOnlyList<GroupDto>> ListAsync(CancellationToken ct = default) => groups.ListAsync(ct);

    public async Task<GroupDetailsDto> GetAsync(Guid id, CancellationToken ct = default)
    {
        var dto = await groups.GetDtoAsync(id, ct) ?? throw new NotFoundException("Guruh topilmadi.");
        var members = await groups.ListMembersAsync(id, ct);
        return new GroupDetailsDto(dto, members);
    }

    public async Task<GroupDto> CreateAsync(SaveGroupRequest request, Actor actor, CancellationToken ct = default)
    {
        var name = request.Name.Trim();
        if (await groups.NameExistsAsync(name, null, ct))
        {
            throw new ConflictException($"'{name}' nomli guruh allaqachon mavjud.");
        }

        var group = new Group
        {
            Name = name,
            Description = SubjectService.TrimToNull(request.Description),
            AcademicYear = request.AcademicYear,
            CuratorId = actor.IsAdmin ? await ResolveCuratorAsync(request.CuratorId, ct) : actor.Id
        };

        groups.Add(group);
        Log("group.created", group.Id, actor);
        await unitOfWork.SaveChangesAsync(ct);

        return (await groups.GetDtoAsync(group.Id, ct))!;
    }

    public async Task<GroupDto> UpdateAsync(Guid id, SaveGroupRequest request, Actor actor, CancellationToken ct = default)
    {
        var group = await GetManageableAsync(id, actor, ct);

        var name = request.Name.Trim();
        if (!string.Equals(name, group.Name, StringComparison.Ordinal) && await groups.NameExistsAsync(name, id, ct))
        {
            throw new ConflictException($"'{name}' nomli guruh allaqachon mavjud.");
        }

        group.Name = name;
        group.Description = SubjectService.TrimToNull(request.Description);
        group.AcademicYear = request.AcademicYear;
        if (actor.IsAdmin && request.CuratorId != group.CuratorId)
        {
            group.CuratorId = await ResolveCuratorAsync(request.CuratorId, ct);
        }

        Log("group.updated", group.Id, actor);
        await unitOfWork.SaveChangesAsync(ct);

        return (await groups.GetDtoAsync(group.Id, ct))!;
    }

    public async Task DeleteAsync(Guid id, Actor actor, CancellationToken ct = default)
    {
        var group = await GetManageableAsync(id, actor, ct);
        groups.Remove(group);
        Log("group.deleted", group.Id, actor);
        await unitOfWork.SaveChangesAsync(ct);
    }

    public async Task<GroupDetailsDto> AddMembersAsync(Guid id, IReadOnlyList<Guid> studentIds, Actor actor, CancellationToken ct = default)
    {
        var group = await GetManageableAsync(id, actor, ct);

        var requested = studentIds.Distinct().ToList();
        var students = await users.GetByIdsAsync(requested, ct);
        var invalid = requested.Except(students.Where(u => u.RoleId == UserRole.Student && u.IsActive).Select(u => u.Id)).ToList();
        if (invalid.Count > 0)
        {
            throw new ValidationFailedException("Guruhga faqat faol talabalarni qo'shish mumkin. Noto'g'ri: " + string.Join(", ", invalid));
        }

        var existing = (await groups.GetMemberUserIdsAsync(id, ct)).ToHashSet();
        var added = 0;
        foreach (var studentId in requested.Where(s => !existing.Contains(s)))
        {
            groups.AddMember(new GroupMember { GroupId = group.Id, UserId = studentId });
            added++;
        }

        if (added > 0)
        {
            Log("group.members_added", group.Id, actor, $$"""{"count":{{added}}}""");
            await unitOfWork.SaveChangesAsync(ct);
        }

        return await GetAsync(id, ct);
    }

    public async Task RemoveMemberAsync(Guid id, Guid userId, Actor actor, CancellationToken ct = default)
    {
        var group = await GetManageableAsync(id, actor, ct);
        var member = await groups.GetMemberAsync(group.Id, userId, ct)
            ?? throw new NotFoundException("Talaba bu guruhda emas.");

        groups.RemoveMember(member);
        Log("group.member_removed", group.Id, actor, $$"""{"userId":"{{userId}}"}""");
        await unitOfWork.SaveChangesAsync(ct);
    }

    private async Task<Group> GetManageableAsync(Guid id, Actor actor, CancellationToken ct)
    {
        var group = await groups.GetByIdAsync(id, ct) ?? throw new NotFoundException("Guruh topilmadi.");
        if (!actor.IsAdmin && group.CuratorId != actor.Id)
        {
            throw new ForbiddenException("Guruhni faqat uning kuratori yoki administrator o'zgartira oladi.");
        }

        return group;
    }

    private async Task<Guid?> ResolveCuratorAsync(Guid? curatorId, CancellationToken ct)
    {
        if (curatorId is not { } id)
        {
            return null;
        }

        var curator = await users.GetByIdAsync(id, ct);
        if (curator is null || curator.RoleId != UserRole.Teacher || !curator.IsActive)
        {
            throw new ValidationFailedException("Kurator faol o'qituvchi bo'lishi kerak.");
        }

        return curator.Id;
    }

    private void Log(string action, Guid groupId, Actor actor, string? details = null) => activityLogs.Add(new ActivityLog
    {
        Action = action,
        UserId = actor.Id,
        EntityName = nameof(Group),
        EntityId = groupId,
        Details = details
    });
}
