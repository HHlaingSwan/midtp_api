using Idtp.DBAccess.Context;
using Idtp.Entity.Entities;
using Idtp.Entity.Enums;
using Idtp.Service.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Idtp.DBAccess.Repositories;

internal sealed class TourRepository(AppDbContext dbContext) : ITourRepository
{
    public Task<TourOperatorProfile?> GetOperatorProfileByOrganizationAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default) =>
        dbContext.TourOperatorProfiles.FirstOrDefaultAsync(t => t.OrganizationId == organizationId, cancellationToken);

    public Task<TourOperatorProfile?> GetOperatorProfileByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        dbContext.TourOperatorProfiles.FirstOrDefaultAsync(t => t.Id == id, cancellationToken);

    public Task<TourPackage?> GetPackageByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        dbContext.TourPackages.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public async Task<IReadOnlyList<TourPackage>> ListPackagesByOrganizationAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default) =>
        await dbContext.TourPackages
            .Where(p => p.OrganizationId == organizationId)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync(cancellationToken);

    public async Task<(IReadOnlyList<TourPackage> Items, int TotalCount)> SearchPublishedPackagesAsync(
        Guid? regionId,
        int? maxDurationDays,
        decimal? maxPrice,
        string? search,
        bool? featuredOnly,
        int offset,
        int limit,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.TourPackages
            .Where(p => p.Status == ListingStatus.Published
                && p.Organization != null
                && p.Organization.Status == OrganizationStatus.Verified);

        if (regionId.HasValue)
        {
            query = query.Where(p =>
                p.RegionId == regionId.Value ||
                p.TownshipId == regionId.Value ||
                p.DestinationRegionIds.Contains(regionId.Value));
        }

        if (maxDurationDays.HasValue)
        {
            query = query.Where(p => p.DurationDays <= maxDurationDays.Value);
        }

        if (maxPrice.HasValue)
        {
            query = query.Where(p => p.PriceAmount <= maxPrice.Value);
        }

        if (featuredOnly == true)
        {
            query = query.Where(p => p.IsFeatured);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search}%";
            query = query.Where(p =>
                EF.Functions.ILike(p.NameEn, pattern) ||
                EF.Functions.ILike(p.NameMy, pattern) ||
                (p.DescriptionEn != null && EF.Functions.ILike(p.DescriptionEn, pattern)));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(p => p.IsFeatured)
            .ThenBy(p => p.FeaturedOrder ?? int.MaxValue)
            .ThenByDescending(p => p.PublishedAt)
            .Skip(offset)
            .Take(limit)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<(IReadOnlyList<TourOperatorProfile> Items, int TotalCount)> SearchPublishedOperatorsAsync(
        Guid? regionId,
        string? search,
        bool? featuredOnly,
        int offset,
        int limit,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.TourOperatorProfiles
            .Where(t => t.Status == ListingStatus.Published
                && t.Organization != null
                && t.Organization.Status == OrganizationStatus.Verified);

        if (regionId.HasValue)
        {
            query = query.Where(t =>
                t.RegionId == regionId.Value ||
                t.TownshipId == regionId.Value ||
                t.OperatingRegionIds.Contains(regionId.Value));
        }

        if (featuredOnly == true)
        {
            query = query.Where(t => t.IsFeatured);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search}%";
            query = query.Where(t =>
                EF.Functions.ILike(t.NameEn, pattern) ||
                EF.Functions.ILike(t.NameMy, pattern) ||
                (t.DescriptionEn != null && EF.Functions.ILike(t.DescriptionEn, pattern)));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(t => t.IsFeatured)
            .ThenBy(t => t.FeaturedOrder ?? int.MaxValue)
            .ThenByDescending(t => t.PublishedAt)
            .Skip(offset)
            .Take(limit)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<IReadOnlyList<TourOperatorProfile>> ListPendingOperatorsAsync(CancellationToken cancellationToken = default) =>
        await dbContext.TourOperatorProfiles
            .Where(t => t.Status == ListingStatus.PendingReview)
            .OrderBy(t => t.SubmittedAt)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<TourPackage>> ListPendingPackagesAsync(CancellationToken cancellationToken = default) =>
        await dbContext.TourPackages
            .Where(p => p.Status == ListingStatus.PendingReview)
            .OrderBy(p => p.SubmittedAt)
            .ToListAsync(cancellationToken);

    public void AddOperatorProfile(TourOperatorProfile profile) => dbContext.TourOperatorProfiles.Add(profile);

    public void UpdateOperatorProfile(TourOperatorProfile profile) => dbContext.TourOperatorProfiles.Update(profile);

    public void AddPackage(TourPackage package) => dbContext.TourPackages.Add(package);

    public void UpdatePackage(TourPackage package) => dbContext.TourPackages.Update(package);

    public void RemovePackage(TourPackage package) => dbContext.TourPackages.Remove(package);
}
