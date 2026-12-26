using Idtp.Entity.Entities;

namespace Idtp.Service.Interfaces.Repositories;

public interface IAuditRepository
{
    Task<AuditLog?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<AuditLog> Items, int TotalCount)> ListAsync(
        Guid? actorUserId,
        string? action,
        string? entityType,
        DateTimeOffset? fromUtc,
        DateTimeOffset? toUtc,
        int offset,
        int limit,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AuditLog>> ListForExportAsync(
        Guid? actorUserId,
        string? action,
        string? entityType,
        DateTimeOffset fromUtc,
        DateTimeOffset toUtc,
        int maxRows,
        CancellationToken cancellationToken = default);
    void Add(AuditLog auditLog);
}
