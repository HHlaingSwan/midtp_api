using Idtp.DBAccess.Context;
using Idtp.Entity.Entities;
using Idtp.Entity.Enums;
using Idtp.Service.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Idtp.DBAccess.Repositories;

internal sealed class RegionalTipRepository(AppDbContext dbContext) : IRegionalTipRepository
{
    public Task<RegionalTip?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.RegionalTips.FirstOrDefaultAsync(t => t.Id == id, cancellationToken);

    public async Task<(IReadOnlyList<RegionalTip> Items, int TotalCount)> ListAsync(
        Guid? regionId,
        RegionalTipType? tipType,
        ListingStatus? status,
        string? search,
        int offset,
        int limit,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.RegionalTips.AsQueryable();

        if (regionId.HasValue)
        {
            query = query.Where(t => t.RegionId == regionId.Value);
        }

        if (tipType.HasValue)
        {
            query = query.Where(t => t.TipType == tipType.Value);
        }

        if (status.HasValue)
        {
            query = query.Where(t => t.Status == status.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search}%";
            query = query.Where(t =>
                EF.Functions.ILike(t.TitleEn, pattern) ||
                EF.Functions.ILike(t.TitleMy, pattern) ||
                EF.Functions.ILike(t.ContentEn, pattern) ||
                EF.Functions.ILike(t.ContentMy, pattern));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(t => t.PublishedAt ?? t.CreatedAt)
            .Skip(offset)
            .Take(limit)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public void Add(RegionalTip tip) => dbContext.RegionalTips.Add(tip);

    public void Update(RegionalTip tip) => dbContext.RegionalTips.Update(tip);
}
