using Idtp.Entity.Entities;

namespace Idtp.Service.Interfaces.Repositories;

public interface ISessionRepository
{
    Task<UserSession?> GetActiveWithUserByTokenHashAsync(
        string tokenHash,
        DateTimeOffset now,
        CancellationToken cancellationToken = default);

    void Add(UserSession session);
    void Update(UserSession session);

    Task RevokeByTokenHashAsync(
        string tokenHash,
        DateTimeOffset revokedAt,
        CancellationToken cancellationToken = default);

    Task RevokeAllForUserAsync(
        Guid userId,
        DateTimeOffset revokedAt,
        Guid? exceptSessionId = null,
        CancellationToken cancellationToken = default);
}
