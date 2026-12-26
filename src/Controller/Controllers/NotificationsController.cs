using Idtp.Controller.Extensions;
using Idtp.Controller.Filters;
using Idtp.Service.Common.Interfaces;
using Idtp.Service.Common.Models;
using Idtp.Service.Dtos.Bookings;
using Idtp.Service.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Idtp.Controller.Controllers;

[ApiController]
[Authorize]
[Idempotent]
[Route("api/v1/me/notifications")]
public sealed class NotificationsController(
    INotificationService notificationService,
    ICurrentUser currentUser) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(NotificationInboxResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListMyNotifications(
        [FromQuery(Name = "unread_only")] bool unreadOnly = false,
        [FromQuery] int? page = null,
        [FromQuery(Name = "page_size")] int? pageSize = null,
        CancellationToken cancellationToken = default)
    {
        var result = await notificationService.ListMyNotificationsAsync(
            currentUser.UserId,
            unreadOnly,
            new PaginationParams(page, pageSize),
            cancellationToken);

        return result.ToActionResult(this);
    }

    [HttpPost("{id:guid}/read")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> MarkRead(Guid id, CancellationToken cancellationToken)
    {
        var result = await notificationService.MarkReadAsync(currentUser.UserId, id, cancellationToken);
        return result.ToActionResult(this, "Notification marked as read.");
    }

    [HttpPost("read-all")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> MarkAllRead(CancellationToken cancellationToken)
    {
        var result = await notificationService.MarkAllReadAsync(currentUser.UserId, cancellationToken);
        return result.ToActionResult(this, "All notifications marked as read.");
    }
}
