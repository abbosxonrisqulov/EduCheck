using EduCheck.API.Authorization;
using EduCheck.Application.DTOs.Users;
using EduCheck.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduCheck.API.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/users")]
[Produces("application/json")]
public sealed class UsersController(IUserService users, IAuthorizationService authorization) : ControllerBase
{
    /// <summary>Barcha foydalanuvchilar ro'yxati (faqat Admin).</summary>
    [HttpGet]
    [Authorize(Policy = Policies.AdminOnly)]
    public Task<PagedResult<UserDto>> List([FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default) =>
        users.ListAsync(page, pageSize, ct);

    /// <summary>Foydalanuvchi ma'lumotlari: Admin hammasini, boshqalar faqat o'zini ko'radi.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<UserDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<UserDto>> Get(Guid id, CancellationToken ct)
    {
        var result = await authorization.AuthorizeAsync(User, new OwnedResource(id), Policies.OwnerOrAdmin);
        if (!result.Succeeded)
        {
            return Forbid();
        }

        return await users.GetAsync(id, ct);
    }

    /// <summary>Istalgan roldagi foydalanuvchi yaratish, masalan o'qituvchi (faqat Admin).</summary>
    [HttpPost]
    [Authorize(Policy = Policies.AdminOnly)]
    [ProducesResponseType<UserDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<UserDto>> Create(CreateUserRequest request, CancellationToken ct)
    {
        var user = await users.CreateAsync(request, User.GetRequiredUserId(), ct);
        return CreatedAtAction(nameof(Get), new { id = user.Id }, user);
    }

    /// <summary>Foydalanuvchi rolini o'zgartirish (faqat Admin). Uning refresh tokenlari bekor qilinadi.</summary>
    [HttpPut("{id:guid}/role")]
    [Authorize(Policy = Policies.AdminOnly)]
    public Task<UserDto> ChangeRole(Guid id, ChangeRoleRequest request, CancellationToken ct) =>
        users.ChangeRoleAsync(id, request.Role, User.GetRequiredUserId(), ct);
}
