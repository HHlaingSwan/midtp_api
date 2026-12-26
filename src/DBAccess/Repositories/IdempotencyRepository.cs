using Idtp.DBAccess.Context;
using Idtp.Entity.Entities;
using Idtp.Service.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Idtp.DBAccess.Repositories;

internal sealed class IdempotencyRepository(AppDbContext dbContext) : IIdempotencyRepository
{
    public async Task<IdempotencyAcquireResult> TryAcquireAsync(
        string scopeKey,
        string keyHash,
        string route,
        string requestHash,
        DateTimeOffset now,
        TimeSpan ttl,
        CancellationToken cancellationToken = default)
    {
        var existing = await dbContext.IdempotencyRecords
            .FirstOrDefaultAsync(
                r => r.ScopeKey == scopeKey && r.KeyHash == keyHash,
                cancellationToken);

        if (existing is not null)
        {
            if (existing.ExpiresAt > now)
            {
                return new IdempotencyAcquireResult(IdempotencyAcquireStatus.ExistingFound, existing);
            }

            await dbContext.IdempotencyRecords
                .Where(r => r.Id == existing.Id)
                .ExecuteDeleteAsync(cancellationToken);
        }

        var record = new IdempotencyRecord
        {
            Id = Guid.NewGuid(),
            ScopeKey = scopeKey,
            KeyHash = keyHash,
            Route = route.Length > 256 ? route[..256] : route,
            RequestHash = requestHash,
            IsCompleted = false,
            CreatedAt = now,
            ExpiresAt = now.Add(ttl)
        };

        dbContext.IdempotencyRecords.Add(record);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            dbContext.Entry(record).State = EntityState.Detached;
            return new IdempotencyAcquireResult(IdempotencyAcquireStatus.AcquiredNew, record);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            dbContext.Entry(record).State = EntityState.Detached;
            return new IdempotencyAcquireResult(IdempotencyAcquireStatus.ConcurrentConflict, null);
        }
    }

    public Task CompleteAsync(
        Guid recordId,
        int statusCode,
        string? contentType,
        string responseBody,
        CancellationToken cancellationToken = default) =>
        dbContext.IdempotencyRecords
            .Where(r => r.Id == recordId)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(r => r.IsCompleted, true)
                    .SetProperty(r => r.StatusCode, statusCode)
                    .SetProperty(r => r.ResponseContentType, contentType)
                    .SetProperty(r => r.ResponseBody, responseBody),
                cancellationToken);

    public Task ReleaseAsync(
        Guid recordId,
        CancellationToken cancellationToken = default) =>
        dbContext.IdempotencyRecords
            .Where(r => r.Id == recordId)
            .ExecuteDeleteAsync(cancellationToken);

    public Task<int> PurgeExpiredAsync(
        DateTimeOffset now,
        CancellationToken cancellationToken = default) =>
        dbContext.IdempotencyRecords
            .Where(r => r.ExpiresAt <= now)
            .ExecuteDeleteAsync(cancellationToken);
}
