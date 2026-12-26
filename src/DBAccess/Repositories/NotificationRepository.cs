using Idtp.DBAccess.Context;
using Idtp.Entity.Entities;
using Idtp.Service.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Idtp.DBAccess.Repositories;

internal sealed class NotificationRepository(AppDbContext dbContext) : INotificationRepository
{
    public Task<Notification?> GetByIdForUserAsync(
        Guid id,
        Guid userId,
        CancellationToken cancellationToken = default) =>
        dbContext.Notifications.FirstOrDefaultAsync(
            n => n.Id == id && n.RecipientUserId == userId,
            cancellationToken);

    public async Task<(IReadOnlyList<Notification> Items, int TotalCount, int UnreadCount)> ListForUserAsync(
        Guid userId,
        bool unreadOnly,
        int offset,
        int limit,
        CancellationToken cancellationToken = default)
    {
        var baseQuery = dbContext.Notifications.Where(n => n.RecipientUserId == userId);
        var unreadCount = await baseQuery.CountAsync(n => !n.IsRead, cancellationToken);

        var filtered = unreadOnly ? baseQuery.Where(n => !n.IsRead) : baseQuery;
        var totalCount = unreadOnly ? unreadCount : await baseQuery.CountAsync(cancellationToken);

        var items = await filtered
            .OrderByDescending(n => n.CreatedAt)
            .Skip(offset)
            .Take(limit)
            .ToListAsync(cancellationToken);

        return (items, totalCount, unreadCount);
    }

    public Task MarkAllReadForUserAsync(
        Guid userId,
        DateTimeOffset readAt,
        CancellationToken cancellationToken = default) =>
        dbContext.Notifications
            .Where(n => n.RecipientUserId == userId && !n.IsRead)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(n => n.IsRead, true)
                    .SetProperty(n => n.ReadAt, readAt),
                cancellationToken);

    public void Add(Notification notification) => dbContext.Notifications.Add(notification);

    public void AddRange(IEnumerable<Notification> notifications) => dbContext.Notifications.AddRange(notifications);

    public void Update(Notification notification) => dbContext.Notifications.Update(notification);
}
