using System.ComponentModel.DataAnnotations;
using EduCheck.Application.DTOs.Auth;
using EduCheck.Domain.Entities;
using EduCheck.Domain.Enums;

namespace EduCheck.Application.DTOs.Users;

public sealed record UserDto(
    Guid Id,
    string Email,
    string FirstName,
    string LastName,
    string Role,
    bool IsActive,
    DateTime CreatedAtUtc,
    DateTime? LastLoginAtUtc,
    string PreferredLanguage = "uz")
{
    public static UserDto FromEntity(User user) => new(
        user.Id, user.Email, user.FirstName, user.LastName, user.RoleId.ToString(),
        user.IsActive, user.CreatedAtUtc, user.LastLoginAtUtc, user.PreferredLanguage);
}

/// <summary>Interfeys tilini profilda saqlash.</summary>
public sealed record UpdateLanguageRequest(
    [Required, RegularExpression("^(uz|ru|en)$", ErrorMessage = "Til uz, ru yoki en bo'lishi kerak.")] string Language);

/// <summary>Administrator istalgan roldagi foydalanuvchini (masalan, o'qituvchini) yaratadi.</summary>
public sealed record CreateUserRequest(
    [Required, EmailAddress, MaxLength(256)] string Email,
    [Required, RegularExpression(PasswordRules.Pattern, ErrorMessage = PasswordRules.Message)] string Password,
    [Required, MaxLength(100)] string FirstName,
    [Required, MaxLength(100)] string LastName,
    [Required, EnumDataType(typeof(UserRole))] UserRole Role);

public sealed record ChangeRoleRequest(
    [Required, EnumDataType(typeof(UserRole))] UserRole Role);

public sealed record ChangeStatusRequest(bool IsActive);

/// <summary>O'qituvchi guruhga talaba qo'shishda ishlatadigan qisqa ma'lumot.</summary>
public sealed record UserSummaryDto(Guid Id, string Email, string FirstName, string LastName);

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize);
