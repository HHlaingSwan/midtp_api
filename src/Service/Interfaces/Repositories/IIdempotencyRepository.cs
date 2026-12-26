using Idtp.Entity.Entities;

namespace Idtp.Service.Interfaces.Repositories;

public enum IdempotencyAcquireStatus
{
    AcquiredNew = 0,
    ExistingFound = 1,
    ConcurrentConflict = 2
}

public sealed record IdempotencyAcquireResult(
    IdempotencyAcquireStatus Status,
    IdempotencyRecord? Record);

public interface IIdempotencyRepository
{
    Task<IdempotencyAcquireResult> TryAcquireAsync(
        string scopeKey,
        string keyHash,
        string route,
        string requestHash,
        DateTimeOffset now,
        TimeSpan ttl,
        CancellationToken cancellationToken = default);

    Task CompleteAsync(
        Guid recordId,
        int statusCode,
        string? contentType,
        string responseBody,
        CancellationToken cancellationToken = default);

    Task ReleaseAsync(
        Guid recordId,
        CancellationToken cancellationToken = default);

    Task<int> PurgeExpiredAsync(
        DateTimeOffset now,
        CancellationToken cancellationToken = default);
}
