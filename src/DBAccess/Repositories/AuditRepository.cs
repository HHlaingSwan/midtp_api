using Idtp.DBAccess.Context;
using Idtp.Entity.Entities;
using Idtp.Service.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Idtp.DBAccess.Repositories;

internal sealed class AuditRepository(AppDbContext dbContext) : IAuditRepository
{
    public Task<AuditLog?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.AuditLogs.FirstOrDefaultAsync(a => a.Id == id, cancellationToken);

    public async Task<(IReadOnlyList<AuditLog> Items, int TotalCount)> ListAsync(
        Guid? actorUserId,
        string? action,
        string? entityType,
        DateTimeOffset? fromUtc,
        DateTimeOffset? toUtc,
        int offset,
        int limit,
        CancellationToken cancellationToken = default)
    {
        var query = BuildFilteredQuery(actorUserId, action, entityType, fromUtc, toUtc);
        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(a => a.CreatedAt)
            .Skip(offset)
            .Take(limit)
            .ToListAsync(cancellationToken);

        return (items, total);
    }

    public async Task<IReadOnlyList<AuditLog>> ListForExportAsync(
        Guid? actorUserId,
        string? action,
        string? entityType,
        DateTimeOffset fromUtc,
        DateTimeOffset toUtc,
        int maxRows,
        CancellationToken cancellationToken = default) =>
        await BuildFilteredQuery(actorUserId, action, entityType, fromUtc, toUtc)
            .OrderByDescending(a => a.CreatedAt)
            .Take(maxRows)
            .ToListAsync(cancellationToken);

    public void Add(AuditLog auditLog) => dbContext.AuditLogs.Add(auditLog);

    private IQueryable<AuditLog> BuildFilteredQuery(
        Guid? actorUserId,
        string? action,
        string? entityType,
        DateTimeOffset? fromUtc,
        DateTimeOffset? toUtc)
    {
        var query = dbContext.AuditLogs.AsQueryable();

        if (actorUserId.HasValue)
        {
            query = query.Where(a => a.ActorUserId == actorUserId.Value);
        }

        if (!string.IsNullOrWhiteSpace(action))
        {
            query = query.Where(a => a.Action == action);
        }

        if (!string.IsNullOrWhiteSpace(entityType))
        {
            query = query.Where(a => a.EntityType == entityType);
        }

        if (fromUtc.HasValue)
        {
            query = query.Where(a => a.CreatedAt >= fromUtc.Value);
        }

        if (toUtc.HasValue)
        {
            query = query.Where(a => a.CreatedAt <= toUtc.Value);
        }

        return query;
    }
}
