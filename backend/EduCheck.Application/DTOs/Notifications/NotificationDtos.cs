using EduCheck.Domain.Enums;

namespace EduCheck.Application.DTOs.Notifications;

public sealed record NotificationDto(
    Guid Id,
    NotificationType Type,
    string Title,
    string Message,
    string? Link,
    bool IsRead,
    DateTime CreatedAtUtc);

public sealed record NotificationPageDto(
    IReadOnlyList<NotificationDto> Items,
    int Total,
    int UnreadCount,
    int Page,
    int PageSize);

public sealed record UnreadCountDto(int UnreadCount);
