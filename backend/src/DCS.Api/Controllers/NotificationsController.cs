using DCS.Application.Interfaces;
using DCS.Domain.Interfaces.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DCS.Api.Controllers;

[ApiController]
[Route("api/v1/notifications")]
[Authorize]
public class NotificationsController : ControllerBase
{
    private readonly INotificationRepository _notifications;
    private readonly ICurrentUserService     _currentUser;
    private readonly IUnitOfWork            _uow;

    public NotificationsController(
        INotificationRepository notifications,
        ICurrentUserService     currentUser,
        IUnitOfWork            uow)
    {
        _notifications = notifications;
        _currentUser   = currentUser;
        _uow           = uow;
    }

    /// <summary>GET /api/v1/notifications — the caller's notification inbox.</summary>
    [HttpGet]
    public async Task<IActionResult> GetNotifications(
        [FromQuery] bool unreadOnly = false,
        [FromQuery] int  page       = 1,
        [FromQuery] int  pageSize   = 20,
        CancellationToken ct        = default)
    {
        pageSize = Math.Clamp(pageSize, 1, 100);

        var (items, total, unread) = await _notifications.GetForUserAsync(
            _currentUser.UserId, unreadOnly, page, pageSize, ct);

        var dtos = items.Select(n => new
        {
            n.Id,
            n.EventType,
            n.Title,
            n.Message,
            n.DocumentId,
            n.IsRead,
            n.CreatedAt,
        });

        return Ok(new
        {
            Items       = dtos,
            TotalCount  = total,
            UnreadCount = unread,
        });
    }

    /// <summary>PATCH /api/v1/notifications/{id}/read — mark one notification as read.</summary>
    [HttpPatch("{id:guid}/read")]
    public async Task<IActionResult> MarkRead(Guid id, CancellationToken ct)
    {
        var notification = await _notifications.GetByIdAsync(id, ct);

        if (notification is null || notification.RecipientId != _currentUser.UserId)
            return NotFound();

        notification.MarkRead();
        await _notifications.UpdateAsync(notification, ct);
        await _uow.SaveChangesAsync(ct);

        return NoContent();
    }

    /// <summary>PATCH /api/v1/notifications/read-all — mark all of the caller's notifications as read.</summary>
    [HttpPatch("read-all")]
    public async Task<IActionResult> MarkAllRead(CancellationToken ct)
    {
        await _notifications.MarkAllReadAsync(_currentUser.UserId, ct);
        // MarkAllReadAsync uses ExecuteUpdateAsync which bypasses SaveChanges
        return NoContent();
    }

    /// <summary>DELETE /api/v1/notifications/{id} — dismiss (soft-delete) a notification.</summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DismissNotification(Guid id, CancellationToken ct)
    {
        var notification = await _notifications.GetByIdAsync(id, ct);

        if (notification is null || notification.RecipientId != _currentUser.UserId)
            return NotFound();

        notification.Dismiss();
        await _notifications.UpdateAsync(notification, ct);
        await _uow.SaveChangesAsync(ct);

        return NoContent();
    }
}
