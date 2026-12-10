using System.ComponentModel.DataAnnotations;

namespace EduCheck.Application.DTOs.Groups;

public sealed record GroupDto(
    Guid Id,
    string Name,
    string? Description,
    short? AcademicYear,
    Guid? CuratorId,
    string? CuratorName,
    int MemberCount,
    DateTime CreatedAtUtc);

public sealed record GroupMemberDto(Guid UserId, string Email, string FirstName, string LastName, DateTime JoinedAtUtc);

public sealed record GroupDetailsDto(GroupDto Group, IReadOnlyList<GroupMemberDto> Members);

/// <summary>
/// Guruh yaratish/tahrirlash. O'qituvchi yaratgan guruhning kuratori avtomatik o'sha o'qituvchi bo'ladi;
/// kuratorni boshqa o'qituvchiga faqat Admin o'zgartiradi.
/// </summary>
public sealed record SaveGroupRequest(
    [Required, MaxLength(100)] string Name,
    [MaxLength(1000)] string? Description,
    [Range(2000, 2100)] short? AcademicYear,
    Guid? CuratorId);

public sealed record AddGroupMembersRequest(
    [Required, MinLength(1), MaxLength(200)] IReadOnlyList<Guid> StudentIds);
