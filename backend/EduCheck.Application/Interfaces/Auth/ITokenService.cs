using EduCheck.Domain.Entities;

namespace EduCheck.Application.Interfaces.Auth;

public sealed record AccessToken(string Token, DateTime ExpiresAtUtc);

public interface ITokenService
{
    /// <summary>Qisqa muddatli JWT access token yaratadi.</summary>
    AccessToken CreateAccessToken(User user);

    /// <summary>Kriptografik tasodifiy refresh token (mijozga beriladi).</summary>
    string GenerateRefreshToken();

    /// <summary>Refresh tokenning SHA-256 xeshi (bazaga shu saqlanadi).</summary>
    string HashRefreshToken(string refreshToken);

    TimeSpan RefreshTokenLifetime { get; }
}
