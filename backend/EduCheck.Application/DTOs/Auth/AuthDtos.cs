using System.ComponentModel.DataAnnotations;
using EduCheck.Application.DTOs.Users;

namespace EduCheck.Application.DTOs.Auth;

public static class PasswordRules
{
    /// <summary>Kamida 8 belgi, kamida bitta harf va bitta raqam.</summary>
    public const string Pattern = @"^(?=.*\p{L})(?=.*\d).{8,128}$";
    public const string Message = "Parol kamida 8 belgidan iborat bo'lib, harf va raqam qatnashishi kerak.";
}

public sealed record RegisterRequest(
    [Required, EmailAddress, MaxLength(256)] string Email,
    [Required, RegularExpression(PasswordRules.Pattern, ErrorMessage = PasswordRules.Message)] string Password,
    [Required, MaxLength(100)] string FirstName,
    [Required, MaxLength(100)] string LastName);

public sealed record LoginRequest(
    [Required, EmailAddress] string Email,
    [Required] string Password);

public sealed record RefreshTokenRequest(
    [Required] string RefreshToken);

public sealed record AuthResponse(
    string AccessToken,
    DateTime AccessTokenExpiresAtUtc,
    string RefreshToken,
    DateTime RefreshTokenExpiresAtUtc,
    string TokenType,
    UserDto User);
