using Idtp.DBAccess.Context;
using Idtp.Entity.Entities;
using Idtp.Entity.Enums;
using Idtp.Service.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Idtp.DBAccess.Repositories;

internal sealed class GuideRepository(AppDbContext dbContext) : IGuideRepository
{
    public Task<GuideProfile?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.GuideProfiles.FirstOrDefaultAsync(g => g.Id == id, cancellationToken);

    public async Task<IReadOnlyList<GuideProfile>> ListByOrganizationAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default) =>
        await dbContext.GuideProfiles
            .Where(g => g.OrganizationId == organizationId)
            .OrderByDescending(g => g.CreatedAt)
            .ToListAsync(cancellationToken);

    public async Task<(IReadOnlyList<GuideProfile> Items, int TotalCount)> SearchPublishedAsync(
        Guid? regionId,
        string? language,
        string? search,
        bool? featuredOnly,
        int offset,
        int limit,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.GuideProfiles
            .Where(g => g.Status == ListingStatus.Published
                && g.Organization != null
                && g.Organization.Status == OrganizationStatus.Verified);

        if (regionId.HasValue)
        {
            query = query.Where(g =>
                g.RegionId == regionId.Value ||
                g.TownshipId == regionId.Value ||
                g.OperatingRegionIds.Contains(regionId.Value));
        }

        if (!string.IsNullOrWhiteSpace(language))
        {
            query = query.Where(g => g.Languages.Contains(language));
        }

        if (featuredOnly == true)
        {
            query = query.Where(g => g.IsFeatured);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search}%";
            query = query.Where(g =>
                EF.Functions.ILike(g.NameEn, pattern) ||
                EF.Functions.ILike(g.NameMy, pattern) ||
                (g.DescriptionEn != null && EF.Functions.ILike(g.DescriptionEn, pattern)));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(g => g.IsFeatured)
            .ThenBy(g => g.FeaturedOrder ?? int.MaxValue)
            .ThenByDescending(g => g.PublishedAt)
            .Skip(offset)
            .Take(limit)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<IReadOnlyList<GuideProfile>> ListPendingReviewAsync(CancellationToken cancellationToken = default) =>
        await dbContext.GuideProfiles
            .Where(g => g.Status == ListingStatus.PendingReview)
            .OrderBy(g => g.SubmittedAt)
            .ToListAsync(cancellationToken);

    public void Add(GuideProfile guide) => dbContext.GuideProfiles.Add(guide);

    public void Update(GuideProfile guide) => dbContext.GuideProfiles.Update(guide);
}
