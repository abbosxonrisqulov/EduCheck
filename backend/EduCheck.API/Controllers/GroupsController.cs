using EduCheck.API.Authorization;
using EduCheck.Application.DTOs.Groups;
using EduCheck.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduCheck.API.Controllers;

/// <summary>O'quv guruhlari va ularning a'zolari. O'zgartirish: guruh kuratori yoki Admin.</summary>
[ApiController]
[Authorize(Policy = Policies.TeacherOrAdmin)]
[Route("api/v1/groups")]
[Produces("application/json")]
public sealed class GroupsController(IGroupService groups) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<GroupDto>> List(CancellationToken ct) => groups.ListAsync(ct);

    /// <summary>Guruh va uning talabalari.</summary>
    [HttpGet("{id:guid}")]
    public Task<GroupDetailsDto> Get(Guid id, CancellationToken ct) => groups.GetAsync(id, ct);

    [HttpPost]
    [ProducesResponseType<GroupDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<GroupDto>> Create(SaveGroupRequest request, CancellationToken ct)
    {
        var group = await groups.CreateAsync(request, User.ToActor(), ct);
        return CreatedAtAction(nameof(Get), new { id = group.Id }, group);
    }

    [HttpPut("{id:guid}")]
    public Task<GroupDto> Update(Guid id, SaveGroupRequest request, CancellationToken ct) =>
        groups.UpdateAsync(id, request, User.ToActor(), ct);

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await groups.DeleteAsync(id, User.ToActor(), ct);
        return NoContent();
    }

    /// <summary>Guruhga talabalarni qo'shish (allaqachon a'zo bo'lganlar o'tkazib yuboriladi).</summary>
    [HttpPost("{id:guid}/members")]
    public Task<GroupDetailsDto> AddMembers(Guid id, AddGroupMembersRequest request, CancellationToken ct) =>
        groups.AddMembersAsync(id, request.StudentIds, User.ToActor(), ct);

    [HttpDelete("{id:guid}/members/{userId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> RemoveMember(Guid id, Guid userId, CancellationToken ct)
    {
        await groups.RemoveMemberAsync(id, userId, User.ToActor(), ct);
        return NoContent();
    }
}
