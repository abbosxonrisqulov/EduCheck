using EduCheck.API.Authorization;
using EduCheck.Application.DTOs.Notifications;
using EduCheck.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduCheck.API.Controllers;

/// <summary>Joriy foydalanuvchining bildirishnomalari.</summary>
[ApiController]
[Authorize]
[Route("api/v1/notifications")]
[Produces("application/json")]
public sealed class NotificationsController(INotificationService notifications) : ControllerBase
{
    [HttpGet]
    public Task<NotificationPageDto> List([FromQuery] bool unreadOnly = false, [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken ct = default) =>
        notifications.ListAsync(User.GetRequiredUserId(), unreadOnly, page, pageSize, ct);

    [HttpGet("unread-count")]
    public Task<UnreadCountDto> UnreadCount(CancellationToken ct) => notifications.UnreadCountAsync(User.GetRequiredUserId(), ct);

    [HttpPost("{id:guid}/read")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> MarkRead(Guid id, CancellationToken ct)
    {
        await notifications.MarkReadAsync(User.GetRequiredUserId(), id, ct);
        return NoContent();
    }

    [HttpPost("read-all")]
    public async Task<UnreadCountDto> MarkAllRead(CancellationToken ct)
    {
        await notifications.MarkAllReadAsync(User.GetRequiredUserId(), ct);
        return new UnreadCountDto(0);
    }
}
