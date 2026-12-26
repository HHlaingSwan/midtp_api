using Idtp.DBAccess.Context;
using Idtp.Entity.Entities;
using Idtp.Service.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Idtp.DBAccess.Repositories;

internal sealed class SessionRepository(AppDbContext dbContext) : ISessionRepository
{
    public Task<UserSession?> GetActiveWithUserByTokenHashAsync(
        string tokenHash,
        DateTimeOffset now,
        CancellationToken cancellationToken = default) =>
        dbContext.UserSessions
            .Include(s => s.User!)
                .ThenInclude(u => u.UserRoles)
                    .ThenInclude(ur => ur.Role!)
                        .ThenInclude(r => r.RolePermissions)
            .AsSplitQuery()
            .FirstOrDefaultAsync(
                s => s.TokenHash == tokenHash && s.RevokedAt == null && s.ExpiresAt > now,
                cancellationToken);

    public void Add(UserSession session) => dbContext.UserSessions.Add(session);

    public void Update(UserSession session) => dbContext.UserSessions.Update(session);

    public Task RevokeByTokenHashAsync(
        string tokenHash,
        DateTimeOffset revokedAt,
        CancellationToken cancellationToken = default) =>
        dbContext.UserSessions
            .Where(s => s.TokenHash == tokenHash && s.RevokedAt == null)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(s => s.RevokedAt, revokedAt),
                cancellationToken);

    public Task RevokeAllForUserAsync(
        Guid userId,
        DateTimeOffset revokedAt,
        Guid? exceptSessionId = null,
        CancellationToken cancellationToken = default) =>
        dbContext.UserSessions
            .Where(s => s.UserId == userId &&
                        s.RevokedAt == null &&
                        (exceptSessionId == null || s.Id != exceptSessionId.Value))
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(s => s.RevokedAt, revokedAt),
                cancellationToken);
}
