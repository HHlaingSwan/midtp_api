using Idtp.DBAccess.Context;
using Idtp.Entity.Entities;
using Idtp.Entity.Enums;
using Idtp.Service.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Idtp.DBAccess.Repositories;

internal sealed class RetailRepository(AppDbContext dbContext) : IRetailRepository
{
    public Task<RetailListing?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        dbContext.RetailListings.FirstOrDefaultAsync(x => x.Id == id, ct);

    public async Task<IReadOnlyList<RetailListing>> ListByOrganizationAsync(Guid organizationId, CancellationToken ct = default) =>
        await dbContext.RetailListings
            .Where(x => x.OrganizationId == organizationId)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(ct);

    public async Task<(IReadOnlyList<RetailListing> Items, int TotalCount)> SearchPublishedAsync(
        Guid? regionId,
        string? search,
        bool? featuredOnly,
        int offset,
        int limit,
        CancellationToken ct = default)
    {
        var q = dbContext.RetailListings.Where(x => x.Status == ListingStatus.Published);
        if (regionId.HasValue)
        {
            q = q.Where(x => x.RegionId == regionId.Value || x.TownshipId == regionId.Value);
        }
        if (featuredOnly == true)
        {
            q = q.Where(x => x.IsFeatured);
        }
        if (!string.IsNullOrWhiteSpace(search))
        {
            var p = $"%{search}%";
            q = q.Where(x => EF.Functions.ILike(x.NameEn, p) || EF.Functions.ILike(x.NameMy, p));
        }

        var total = await q.CountAsync(ct);
        var items = await q
            .OrderByDescending(x => x.IsFeatured)
            .ThenBy(x => x.FeaturedOrder)
            .ThenByDescending(x => x.PublishedAt)
            .Skip(offset)
            .Take(limit)
            .ToListAsync(ct);

        return (items, total);
    }

    public async Task<IReadOnlyList<RetailListing>> ListPendingReviewAsync(CancellationToken ct = default) =>
        await dbContext.RetailListings
            .Where(x => x.Status == ListingStatus.PendingReview)
            .OrderBy(x => x.SubmittedAt)
            .ToListAsync(ct);

    public void Add(RetailListing item) => dbContext.RetailListings.Add(item);

    public void Update(RetailListing item) => dbContext.RetailListings.Update(item);
}
