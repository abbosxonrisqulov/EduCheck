using EduCheck.Application.Common.Exceptions;
using EduCheck.Application.DTOs.Notifications;
using EduCheck.Application.Interfaces.Persistence;

namespace EduCheck.Application.Services;

public interface INotificationService
{
    Task<NotificationPageDto> ListAsync(Guid userId, bool unreadOnly, int page, int pageSize, CancellationToken ct = default);
    Task<UnreadCountDto> UnreadCountAsync(Guid userId, CancellationToken ct = default);
    Task MarkReadAsync(Guid userId, Guid notificationId, CancellationToken ct = default);
    Task<int> MarkAllReadAsync(Guid userId, CancellationToken ct = default);
}

/// <summary>Foydalanuvchi faqat o'z bildirishnomalarini ko'radi va belgilaydi.</summary>
public sealed class NotificationService(INotificationRepository notifications, IUnitOfWork unitOfWork, TimeProvider time) : INotificationService
{
    public const int MaxPageSize = 100;

    public async Task<NotificationPageDto> ListAsync(Guid userId, bool unreadOnly, int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);
        var items = await notifications.ListAsync(userId, unreadOnly, (page - 1) * pageSize, pageSize, ct);
        var total = await notifications.CountAsync(userId, unreadOnly, ct);
        var unread = unreadOnly ? total : await notifications.CountAsync(userId, true, ct);
        return new NotificationPageDto(items, total, unread, page, pageSize);
    }

    public async Task<UnreadCountDto> UnreadCountAsync(Guid userId, CancellationToken ct = default) =>
        new(await notifications.CountAsync(userId, true, ct));

    public async Task MarkReadAsync(Guid userId, Guid notificationId, CancellationToken ct = default)
    {
        // Boshqa foydalanuvchining bildirishnomasi mavjudligini ham oshkor qilmaymiz (404).
        var notification = await notifications.GetOwnedAsync(notificationId, userId, ct)
                           ?? throw new NotFoundException("Bildirishnoma topilmadi.");
        notification.MarkAsRead(time.GetUtcNow().UtcDateTime);
        await unitOfWork.SaveChangesAsync(ct);
    }

    public Task<int> MarkAllReadAsync(Guid userId, CancellationToken ct = default) =>
        notifications.MarkAllReadAsync(userId, time.GetUtcNow().UtcDateTime, ct);
}
