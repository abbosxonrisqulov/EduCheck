using EduCheck.Application.Common.Exceptions;
using EduCheck.Application.DTOs.Users;
using EduCheck.Application.Interfaces.Auth;
using EduCheck.Application.Interfaces.Persistence;
using EduCheck.Domain.Entities;
using EduCheck.Domain.Enums;

namespace EduCheck.Application.Services;

public interface IUserService
{
    Task<PagedResult<UserDto>> ListAsync(UserFilter filter, int page, int pageSize, CancellationToken ct = default);
    /// <summary>Faol talabalar ichidan qidirish (o'qituvchi guruhga talaba qo'shishda ishlatadi).</summary>
    Task<IReadOnlyList<UserSummaryDto>> SearchStudentsAsync(string? search, int limit, CancellationToken ct = default);
    Task<UserDto> SetActiveAsync(Guid id, bool isActive, Guid changedBy, CancellationToken ct = default);
    Task<UserDto> GetAsync(Guid id, CancellationToken ct = default);
    Task<UserDto> CreateAsync(CreateUserRequest request, Guid createdBy, CancellationToken ct = default);
    Task<UserDto> ChangeRoleAsync(Guid id, UserRole role, Guid changedBy, CancellationToken ct = default);
}

public sealed class UserService(
    IUserRepository users,
    IRefreshTokenRepository refreshTokens,
    IActivityLogRepository activityLogs,
    IUnitOfWork unitOfWork,
    IPasswordHasher passwordHasher,
    TimeProvider time) : IUserService
{
    public const int MaxPageSize = 100;

    public async Task<PagedResult<UserDto>> ListAsync(UserFilter filter, int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);
        filter = filter with { Search = NormalizeSearch(filter.Search) };

        var items = await users.ListAsync(filter, (page - 1) * pageSize, pageSize, ct);
        var total = await users.CountAsync(filter, ct);
        return new PagedResult<UserDto>(items.Select(UserDto.FromEntity).ToList(), total, page, pageSize);
    }

    public async Task<IReadOnlyList<UserSummaryDto>> SearchStudentsAsync(string? search, int limit, CancellationToken ct = default)
    {
        var filter = new UserFilter(UserRole.Student, NormalizeSearch(search), IsActive: true);
        var items = await users.ListAsync(filter, 0, Math.Clamp(limit, 1, MaxPageSize), ct);
        return items.Select(u => new UserSummaryDto(u.Id, u.Email, u.FirstName, u.LastName)).ToList();
    }

    public async Task<UserDto> SetActiveAsync(Guid id, bool isActive, Guid changedBy, CancellationToken ct = default)
    {
        if (id == changedBy)
        {
            throw new ForbiddenException("O'z hisobingizni bloklay olmaysiz.");
        }

        var user = await users.GetByIdAsync(id, ct) ?? throw new NotFoundException("Foydalanuvchi topilmadi.");
        if (user.IsActive == isActive)
        {
            return UserDto.FromEntity(user);
        }

        user.IsActive = isActive;
        if (!isActive)
        {
            // Bloklangan foydalanuvchining barcha sessiyalari darhol tugatiladi.
            var now = time.GetUtcNow().UtcDateTime;
            foreach (var token in await refreshTokens.GetActiveForUserAsync(id, now, ct))
            {
                token.Revoke(now, "User deactivated");
            }
        }

        activityLogs.Add(new ActivityLog
        {
            Action = isActive ? "user.activated" : "user.deactivated",
            UserId = changedBy,
            EntityName = nameof(User),
            EntityId = user.Id
        });
        await unitOfWork.SaveChangesAsync(ct);

        return UserDto.FromEntity(user);
    }

    private static string? NormalizeSearch(string? search)
    {
        var trimmed = search?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed[..Math.Min(trimmed.Length, 100)];
    }

    public async Task<UserDto> GetAsync(Guid id, CancellationToken ct = default)
    {
        var user = await users.GetByIdAsync(id, ct) ?? throw new NotFoundException("Foydalanuvchi topilmadi.");
        return UserDto.FromEntity(user);
    }

    public async Task<UserDto> CreateAsync(CreateUserRequest request, Guid createdBy, CancellationToken ct = default)
    {
        var normalizedEmail = AuthService.NormalizeEmail(request.Email);
        if (await users.ExistsByNormalizedEmailAsync(normalizedEmail, ct))
        {
            throw new ConflictException("Bu email bilan foydalanuvchi allaqachon mavjud.");
        }

        var user = new User
        {
            Email = request.Email.Trim(),
            NormalizedEmail = normalizedEmail,
            PasswordHash = passwordHasher.Hash(request.Password),
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            RoleId = request.Role
        };

        users.Add(user);
        activityLogs.Add(new ActivityLog
        {
            Action = "user.created",
            UserId = createdBy,
            EntityName = nameof(User),
            EntityId = user.Id,
            Details = System.Text.Json.JsonSerializer.Serialize(new { role = request.Role.ToString() })
        });
        await unitOfWork.SaveChangesAsync(ct);

        return UserDto.FromEntity(user);
    }

    public async Task<UserDto> ChangeRoleAsync(Guid id, UserRole role, Guid changedBy, CancellationToken ct = default)
    {
        if (id == changedBy)
        {
            throw new ForbiddenException("O'z rolingizni o'zgartira olmaysiz.");
        }

        var user = await users.GetByIdAsync(id, ct) ?? throw new NotFoundException("Foydalanuvchi topilmadi.");
        if (user.RoleId == role)
        {
            return UserDto.FromEntity(user);
        }

        user.ChangeRole(role);

        // Rol o'zgarganda eski tokenlar bekor qilinadi: foydalanuvchi qayta kirib, yangi rol bilan token oladi.
        var now = time.GetUtcNow().UtcDateTime;
        foreach (var token in await refreshTokens.GetActiveForUserAsync(id, now, ct))
        {
            token.Revoke(now, "Role changed");
        }

        activityLogs.Add(new ActivityLog
        {
            Action = "user.role_changed",
            UserId = changedBy,
            EntityName = nameof(User),
            EntityId = user.Id,
            Details = System.Text.Json.JsonSerializer.Serialize(new { role = role.ToString() })
        });
        await unitOfWork.SaveChangesAsync(ct);

        return UserDto.FromEntity(user);
    }
}
