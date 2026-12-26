using Idtp.Entity.Entities;

namespace Idtp.Service.Interfaces.Repositories;

public interface INotificationRepository
{
    Task<Notification?> GetByIdForUserAsync(Guid id, Guid userId, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<Notification> Items, int TotalCount, int UnreadCount)> ListForUserAsync(
        Guid userId,
        bool unreadOnly,
        int offset,
        int limit,
        CancellationToken cancellationToken = default);
    Task MarkAllReadForUserAsync(Guid userId, DateTimeOffset readAt, CancellationToken cancellationToken = default);

    void Add(Notification notification);
    void AddRange(IEnumerable<Notification> notifications);
    void Update(Notification notification);
}
