using EduCheck.Domain.Common;

namespace EduCheck.Domain.Entities;

/// <summary>
/// Refresh token. Bazada tokenning o'zi emas, faqat SHA-256 xeshi saqlanadi.
/// Har safar yangilanganda eski token bekor qilinadi va yangisi beriladi (rotation).
/// </summary>
public class RefreshToken : BaseEntity
{
    public Guid UserId { get; set; }
    public User? User { get; set; }

    public required string TokenHash { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
    public string? CreatedByIp { get; set; }

    public DateTime? RevokedAtUtc { get; private set; }
    public string? RevokedByIp { get; private set; }
    public string? RevokedReason { get; private set; }
    public string? ReplacedByTokenHash { get; private set; }

    public bool IsRevoked => RevokedAtUtc.HasValue;
    public bool IsExpired(DateTime nowUtc) => nowUtc >= ExpiresAtUtc;
    public bool IsActive(DateTime nowUtc) => !IsRevoked && !IsExpired(nowUtc);

    public void Revoke(DateTime nowUtc, string reason, string? ip = null, string? replacedByTokenHash = null)
    {
        if (IsRevoked)
        {
            return;
        }

        RevokedAtUtc = nowUtc;
        RevokedReason = reason;
        RevokedByIp = ip;
        ReplacedByTokenHash = replacedByTokenHash;
    }
}
