using EduCheck.Domain.Common;
using EduCheck.Domain.Enums;

namespace EduCheck.Domain.Entities;

public class Notification : BaseEntity, IOwnedResource
{
    public Guid UserId { get; set; }
    public User? User { get; set; }

    public NotificationType Type { get; set; } = NotificationType.System;
    public required string Title { get; set; }
    public required string Message { get; set; }
    /// <summary>Frontenddagi tegishli sahifaga havola (ixtiyoriy).</summary>
    public string? Link { get; set; }
    public DateTime? ReadAtUtc { get; set; }

    public bool IsRead => ReadAtUtc.HasValue;
    public Guid OwnerId => UserId;

    public void MarkAsRead(DateTime nowUtc) => ReadAtUtc ??= nowUtc;
}
