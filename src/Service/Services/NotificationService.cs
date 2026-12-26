using Idtp.Entity.Common;
using Idtp.Service.Common.Interfaces;
using Idtp.Service.Common.Models;
using Idtp.Service.Dtos.Bookings;
using Idtp.Service.Interfaces.Repositories;
using Idtp.Service.Interfaces.Services;

namespace Idtp.Service.Services;

public sealed class NotificationService(
    INotificationRepository notificationRepository,
    IUnitOfWork unitOfWork,
    IClock clock) : INotificationService
{
    public async Task<Result<NotificationInboxResponse>> ListMyNotificationsAsync(
        Guid userId,
        bool unreadOnly,
        PaginationParams pagination,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pagination);

        var (items, totalCount, unreadCount) = await notificationRepository.ListForUserAsync(
            userId,
            unreadOnly,
            pagination.Offset,
            pagination.PageSize,
            cancellationToken);

        var dtos = items
            .Select(n => new NotificationDto(
                n.Id,
                n.OrganizationId,
                n.Type.ToString(),
                n.TitleEn,
                n.TitleMy,
                n.BodyEn,
                n.BodyMy,
                n.ReferenceType,
                n.ReferenceId,
                n.IsRead,
                n.ReadAt,
                n.CreatedAt))
            .ToArray();

        return Result<NotificationInboxResponse>.Success(
            new NotificationInboxResponse(dtos, totalCount, unreadCount, pagination.Page, pagination.PageSize));
    }

    public async Task<Result> MarkReadAsync(
        Guid userId,
        Guid notificationId,
        CancellationToken cancellationToken = default)
    {
        var notification = await notificationRepository.GetByIdForUserAsync(notificationId, userId, cancellationToken);
        if (notification is null)
        {
            return Result.Failure(AppError.NotFound("notification_not_found", "Notification was not found."));
        }

        if (!notification.IsRead)
        {
            notification.IsRead = true;
            notification.ReadAt = clock.UtcNow;
            notificationRepository.Update(notification);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return Result.Success();
    }

    public async Task<Result> MarkAllReadAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        await notificationRepository.MarkAllReadForUserAsync(userId, clock.UtcNow, cancellationToken);
        return Result.Success();
    }
}
