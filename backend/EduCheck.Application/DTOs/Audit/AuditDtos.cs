namespace EduCheck.Application.DTOs.Audit;

public sealed record AuditLogDto(
    Guid Id,
    DateTime CreatedAtUtc,
    Guid? UserId,
    string? UserEmail,
    string Action,
    string? EntityName,
    Guid? EntityId,
    string? Details,
    string? IpAddress);

/// <summary>Audit jurnali filtri. Action prefiks bo'yicha (masalan, "auth." yoki "grade.overridden").</summary>
public sealed record AuditLogFilter(Guid? UserId = null, string? Action = null, Guid? EntityId = null, DateTime? FromUtc = null, DateTime? ToUtc = null);
