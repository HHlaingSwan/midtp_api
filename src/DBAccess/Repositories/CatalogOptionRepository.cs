using Idtp.DBAccess.Context;
using Idtp.Entity.Entities;
using Idtp.Service.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Idtp.DBAccess.Repositories;

internal sealed class CatalogOptionRepository(AppDbContext dbContext) : ICatalogOptionRepository
{
    public async Task<IReadOnlyList<CatalogOption>> ListPlatformAsync(
        string? group,
        bool includeInactive,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.CatalogOptions
            .Where(o => o.OrganizationId == null);

        if (!string.IsNullOrWhiteSpace(group))
        {
            var normalized = group.Trim().ToLowerInvariant();
            query = query.Where(o => o.Group == normalized);
        }

        if (!includeInactive)
        {
            query = query.Where(o => o.IsActive);
        }

        return await query
            .OrderBy(o => o.Group)
            .ThenBy(o => o.SortOrder)
            .ThenBy(o => o.NameEn)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<CatalogOption>> ListForOrganizationAsync(
        Guid? organizationId,
        string? group,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.CatalogOptions
            .Where(o => o.IsActive && (o.OrganizationId == null || (organizationId.HasValue && o.OrganizationId == organizationId.Value)));

        if (!string.IsNullOrWhiteSpace(group))
        {
            var normalized = group.Trim().ToLowerInvariant();
            query = query.Where(o => o.Group == normalized);
        }

        return await query
            .OrderBy(o => o.Group)
            .ThenBy(o => o.OrganizationId != null)
            .ThenBy(o => o.SortOrder)
            .ThenBy(o => o.NameEn)
            .ToListAsync(cancellationToken);
    }

    public Task<CatalogOption?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.CatalogOptions.FirstOrDefaultAsync(o => o.Id == id, cancellationToken);

    public Task<bool> ExistsAsync(
        string group,
        string code,
        Guid? organizationId,
        Guid? excludeId = null,
        CancellationToken cancellationToken = default)
    {
        var normalizedGroup = group.Trim().ToLowerInvariant();
        var normalizedCode = code.Trim();

        var query = dbContext.CatalogOptions.Where(o =>
            o.Group == normalizedGroup &&
            o.Code.ToLower() == normalizedCode.ToLower() &&
            o.OrganizationId == organizationId);

        if (excludeId.HasValue)
        {
            query = query.Where(o => o.Id != excludeId.Value);
        }

        return query.AnyAsync(cancellationToken);
    }

    public void Add(CatalogOption option) => dbContext.CatalogOptions.Add(option);
    public void Update(CatalogOption option) => dbContext.CatalogOptions.Update(option);
    public void Remove(CatalogOption option) => dbContext.CatalogOptions.Remove(option);
}
