using Idtp.DBAccess.Context;
using Idtp.Entity.Entities;
using Idtp.Entity.Enums;
using Idtp.Service.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace Idtp.DBAccess.Repositories;

internal sealed class RegionRepository(
    AppDbContext dbContext,
    IMemoryCache memoryCache) : IRegionRepository
{
    private const string ActiveRegionsCacheKey = "geography:active_regions";
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(30);

    public async Task<IReadOnlyList<Region>> GetAllActiveCachedAsync(CancellationToken cancellationToken = default)
    {
        if (memoryCache.TryGetValue(ActiveRegionsCacheKey, out IReadOnlyList<Region>? cached) && cached is not null)
        {
            return cached;
        }

        var items = await dbContext.Regions
            .Where(r => r.IsActive)
            .OrderBy(r => r.SortOrder)
            .ThenBy(r => r.NameEn)
            .ToListAsync(cancellationToken);

        memoryCache.Set(ActiveRegionsCacheKey, (IReadOnlyList<Region>)items, CacheDuration);
        return items;
    }

    public Task<Region?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Regions.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    public Task<Region?> GetByCodeAsync(string normalizedCode, CancellationToken cancellationToken = default) =>
        dbContext.Regions.FirstOrDefaultAsync(r => r.Code == normalizedCode, cancellationToken);

    public Task<bool> CodeExistsAsync(
        string normalizedCode,
        Guid? excludeId = null,
        CancellationToken cancellationToken = default) =>
        dbContext.Regions.AnyAsync(
            r => r.Code == normalizedCode && (excludeId == null || r.Id != excludeId.Value),
            cancellationToken);

    public Task<bool> HasChildrenAsync(Guid regionId, CancellationToken cancellationToken = default) =>
        dbContext.Regions.AnyAsync(r => r.ParentId == regionId, cancellationToken);

    public async Task<(IReadOnlyList<Region> Items, int TotalCount)> ListAdminAsync(
        RegionLevel? level,
        Guid? countryId,
        Guid? parentId,
        bool? isActive,
        string? search,
        int offset,
        int limit,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Regions.AsQueryable();

        if (level.HasValue)
        {
            query = query.Where(r => r.Level == level.Value);
        }

        if (countryId.HasValue)
        {
            query = query.Where(r => r.CountryId == countryId.Value || r.Id == countryId.Value);
        }

        if (parentId.HasValue)
        {
            query = query.Where(r => r.ParentId == parentId.Value);
        }

        if (isActive.HasValue)
        {
            query = query.Where(r => r.IsActive == isActive.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search}%";
            query = query.Where(r =>
                EF.Functions.ILike(r.Code, pattern) ||
                EF.Functions.ILike(r.NameEn, pattern) ||
                EF.Functions.ILike(r.NameMy, pattern));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(r => r.Level)
            .ThenBy(r => r.SortOrder)
            .ThenBy(r => r.NameEn)
            .Skip(offset)
            .Take(limit)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public void Add(Region region) => dbContext.Regions.Add(region);

    public void Update(Region region) => dbContext.Regions.Update(region);

    public void InvalidateCache() => memoryCache.Remove(ActiveRegionsCacheKey);
}
