using EduCheck.Infrastructure.Identity;
using EduCheck.Application.Interfaces.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Caching.Memory;

namespace EduCheck.API.Security;

/// <summary>
/// Bloklangan foydalanuvchining access tokeni muddati tugashini (15 daqiqa) kutmasdan rad etiladi.
/// Har so'rovda bazaga murojaat qilmaslik uchun holat 30 soniya xotirada keshlanadi.
/// </summary>
public static class ActiveUserValidator
{
    public static readonly TimeSpan CacheDuration = TimeSpan.FromSeconds(30);

    public static async Task ValidateAsync(TokenValidatedContext context)
    {
        var id = context.Principal?.FindFirst(AuthClaimTypes.UserId)?.Value;
        if (!Guid.TryParse(id, out var userId))
        {
            context.Fail("Token foydalanuvchi identifikatorisiz.");
            return;
        }

        var services = context.HttpContext.RequestServices;
        var cache = services.GetRequiredService<IMemoryCache>();
        var active = await cache.GetOrCreateAsync($"user-active:{userId}", async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = CacheDuration;
            var user = await services.GetRequiredService<IUserRepository>().GetByIdAsync(userId, context.HttpContext.RequestAborted);
            return user is { IsActive: true };
        });

        if (!active)
        {
            context.Fail("Foydalanuvchi bloklangan yoki o'chirilgan.");
        }
    }

    /// <summary>Holat o'zgarganda keshni darhol tozalash.</summary>
    public static void Invalidate(IMemoryCache cache, Guid userId) => cache.Remove($"user-active:{userId}");
}
