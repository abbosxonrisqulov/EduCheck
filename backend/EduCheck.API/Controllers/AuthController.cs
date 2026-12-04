using EduCheck.API.Authorization;
using EduCheck.API.Extensions;
using EduCheck.Application.DTOs.Auth;
using EduCheck.Application.DTOs.Users;
using EduCheck.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace EduCheck.API.Controllers;

[ApiController]
[Route("api/v1/auth")]
[Produces("application/json")]
public sealed class AuthController(IAuthService auth) : ControllerBase
{
    private string? ClientIp => HttpContext.Connection.RemoteIpAddress?.ToString();

    /// <summary>Yangi talaba sifatida ro'yxatdan o'tish.</summary>
    [AllowAnonymous]
    [HttpPost("register")]
    [EnableRateLimiting(AuthExtensions.AuthRateLimitPolicy)]
    [ProducesResponseType<UserDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserDto>> Register(RegisterRequest request, CancellationToken ct)
    {
        var user = await auth.RegisterAsync(request, ClientIp, ct);
        return CreatedAtAction(nameof(Me), null, user);
    }

    /// <summary>Email va parol bilan kirish. Access va refresh token qaytaradi.</summary>
    [AllowAnonymous]
    [HttpPost("login")]
    [EnableRateLimiting(AuthExtensions.AuthRateLimitPolicy)]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public Task<AuthResponse> Login(LoginRequest request, CancellationToken ct) =>
        auth.LoginAsync(request, ClientIp, ct);

    /// <summary>Refresh token bilan yangi token juftligini olish. Eski refresh token bekor qilinadi.</summary>
    [AllowAnonymous]
    [HttpPost("refresh")]
    [EnableRateLimiting(AuthExtensions.AuthRateLimitPolicy)]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public Task<AuthResponse> Refresh(RefreshTokenRequest request, CancellationToken ct) =>
        auth.RefreshAsync(request.RefreshToken, ClientIp, ct);

    /// <summary>Chiqish: berilgan refresh token bekor qilinadi.</summary>
    [Authorize]
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(RefreshTokenRequest request, CancellationToken ct)
    {
        await auth.LogoutAsync(User.GetRequiredUserId(), request.RefreshToken, ClientIp, ct);
        return NoContent();
    }

    /// <summary>Joriy foydalanuvchi ma'lumotlari.</summary>
    [Authorize]
    [HttpGet("me")]
    [ProducesResponseType<UserDto>(StatusCodes.Status200OK)]
    public Task<UserDto> Me(CancellationToken ct) =>
        auth.GetCurrentUserAsync(User.GetRequiredUserId(), ct);

    /// <summary>Interfeys tilini profilda saqlash (uz, ru, en).</summary>
    [Authorize]
    [HttpPut("me/language")]
    public Task<UserDto> UpdateLanguage(UpdateLanguageRequest request, CancellationToken ct) =>
        auth.UpdateLanguageAsync(User.GetRequiredUserId(), request.Language, ct);
}
