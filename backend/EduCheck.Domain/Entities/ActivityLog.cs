using EduCheck.Domain.Common;

namespace EduCheck.Domain.Entities;

/// <summary>Audit jurnali: kim, qachon, qaysi obyekt ustida qanday amal bajardi.</summary>
public class ActivityLog : BaseEntity
{
    /// <summary>Tizim amallari uchun bo'sh bo'lishi mumkin.</summary>
    public Guid? UserId { get; set; }
    public User? User { get; set; }

    /// <summary>Masalan: "auth.login", "submission.created".</summary>
    public required string Action { get; set; }
    public string? EntityName { get; set; }
    public Guid? EntityId { get; set; }
    /// <summary>Qo'shimcha ma'lumot JSON ko'rinishida.</summary>
    public string? Details { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
}
