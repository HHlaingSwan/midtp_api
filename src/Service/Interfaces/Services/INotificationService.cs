using Idtp.Entity.Common;
using Idtp.Service.Common.Models;
using Idtp.Service.Dtos.Bookings;

namespace Idtp.Service.Interfaces.Services;

public interface INotificationService
{
    Task<Result<NotificationInboxResponse>> ListMyNotificationsAsync(
        Guid userId,
        bool unreadOnly,
        PaginationParams pagination,
        CancellationToken cancellationToken = default);

    Task<Result> MarkReadAsync(
        Guid userId,
        Guid notificationId,
        CancellationToken cancellationToken = default);

    Task<Result> MarkAllReadAsync(
        Guid userId,
        CancellationToken cancellationToken = default);
}
