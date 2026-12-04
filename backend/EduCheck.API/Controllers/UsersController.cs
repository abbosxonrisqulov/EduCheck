using EduCheck.API.Authorization;
using EduCheck.API.Security;
using Microsoft.Extensions.Caching.Memory;
using EduCheck.Application.DTOs.Users;
using EduCheck.Application.Interfaces.Persistence;
using EduCheck.Application.Services;
using EduCheck.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduCheck.API.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/users")]
[Produces("application/json")]
public sealed class UsersController(IUserService users, IAuthorizationService authorization) : ControllerBase
{
    /// <summary>Foydalanuvchilar ro'yxati (faqat Admin). Rol, holat va ism/email bo'yicha filtrlash mumkin.</summary>
    [HttpGet]
    [Authorize(Policy = Policies.AdminOnly)]
    public Task<PagedResult<UserDto>> List(
        [FromQuery] UserRole? role = null,
        [FromQuery] string? search = null,
        [FromQuery] bool? isActive = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default) =>
        users.ListAsync(new UserFilter(role, search, isActive), page, pageSize, ct);

    /// <summary>Faol talabalarni qidirish (O'qituvchi yoki Admin): guruhga talaba qo'shish uchun.</summary>
    [HttpGet("students")]
    [Authorize(Policy = Policies.TeacherOrAdmin)]
    public Task<IReadOnlyList<UserSummaryDto>> SearchStudents([FromQuery] string? search = null, [FromQuery] int limit = 20, CancellationToken ct = default) =>
        users.SearchStudentsAsync(search, limit, ct);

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

    /// <summary>Hisobni bloklash yoki faollashtirish (faqat Admin). Bloklanganda barcha sessiyalar tugatiladi.</summary>
    [HttpPut("{id:guid}/status")]
    [Authorize(Policy = Policies.AdminOnly)]
    public async Task<UserDto> ChangeStatus(Guid id, ChangeStatusRequest request, [FromServices] IMemoryCache cache, CancellationToken ct)
    {
        var result = await users.SetActiveAsync(id, request.IsActive, User.GetRequiredUserId(), ct);
        ActiveUserValidator.Invalidate(cache, id); // bloklash darhol kuchga kiradi
        return result;
    }
}
