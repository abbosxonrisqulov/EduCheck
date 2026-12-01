using EduCheck.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using IAppPasswordHasher = EduCheck.Application.Interfaces.Auth.IPasswordHasher;

namespace EduCheck.Infrastructure.Identity;

/// <summary>
/// ASP.NET Core Identity'ning sinovdan o'tgan xeshlagichi: PBKDF2 + HMAC-SHA512, 100 000 iteratsiya,
/// har bir parol uchun alohida tasodifiy "salt".
/// </summary>
public sealed class PasswordHasher : IAppPasswordHasher
{
    private static readonly PasswordHasher<User> Inner = new();

    public string Hash(string password) => Inner.HashPassword(null!, password);

    public bool Verify(string passwordHash, string password, out bool needsRehash)
    {
        var result = Inner.VerifyHashedPassword(null!, passwordHash, password);
        needsRehash = result == PasswordVerificationResult.SuccessRehashNeeded;
        return result != PasswordVerificationResult.Failed;
    }
}
