using System.Security.Claims;
using EduCheck.Application.Common;
using EduCheck.Domain.Common;
using EduCheck.Domain.Enums;
using EduCheck.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;

namespace EduCheck.API.Authorization;

/// <summary>Avtorizatsiya siyosatlari nomlari.</summary>
public static class Policies
{
    public const string AdminOnly = nameof(AdminOnly);
    public const string TeacherOrAdmin = nameof(TeacherOrAdmin);
    public const string StudentOnly = nameof(StudentOnly);
    /// <summary>Resurs egasi yoki administrator.</summary>
    public const string OwnerOrAdmin = nameof(OwnerOrAdmin);
}

/// <summary>Resurs egasini tekshirish talabi. Resurs sifatida <see cref="IOwnedResource"/> beriladi.</summary>
public sealed class ResourceOwnerRequirement : IAuthorizationRequirement;

/// <summary>
/// Foydalanuvchi resursning egasi bo'lsa (yoki Admin bo'lsa) ruxsat beradi.
/// Ishlatilishi: <c>await authorizationService.AuthorizeAsync(User, resource, Policies.OwnerOrAdmin)</c>.
/// </summary>
public sealed class ResourceOwnerHandler : AuthorizationHandler<ResourceOwnerRequirement, IOwnedResource>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context, ResourceOwnerRequirement requirement, IOwnedResource resource)
    {
        if (context.User.IsInRole(nameof(UserRole.Admin)) || context.User.GetUserId() == resource.OwnerId)
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}

/// <summary>Faqat egasi ma'lum bo'lgan resurs uchun yengil o'ram (obyektni bazadan yuklamasdan tekshirish).</summary>
public sealed record OwnedResource(Guid OwnerId) : IOwnedResource;

public static class ClaimsPrincipalExtensions
{
    public static Guid? GetUserId(this ClaimsPrincipal user) =>
        Guid.TryParse(user.FindFirstValue(AuthClaimTypes.UserId), out var id) ? id : null;

    public static Guid GetRequiredUserId(this ClaimsPrincipal user) =>
        user.GetUserId() ?? throw new UnauthorizedAccessException("Tokenda foydalanuvchi identifikatori yo'q.");

    /// <summary>Tokendagi foydalanuvchi va rol: servislar ruxsatni shu orqali tekshiradi.</summary>
    public static Actor ToActor(this ClaimsPrincipal user) =>
        new(user.GetRequiredUserId(),
            Enum.TryParse<UserRole>(user.FindFirstValue(AuthClaimTypes.Role), out var role)
                ? role
                : throw new UnauthorizedAccessException("Tokenda rol yo'q."));
}
