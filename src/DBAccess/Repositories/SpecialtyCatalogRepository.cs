using Idtp.DBAccess.Context;
using Idtp.Entity.Entities;
using Idtp.Entity.Enums;
using Idtp.Service.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Idtp.DBAccess.Repositories;

internal sealed class SpecialtyCatalogRepository(AppDbContext dbContext) : ISpecialtyCatalogRepository
{
    // Dining
    public Task<DiningListing?> GetDiningByIdAsync(Guid id, CancellationToken ct = default) =>
        dbContext.DiningListings.FirstOrDefaultAsync(x => x.Id == id, ct);

    public async Task<IReadOnlyList<DiningListing>> ListDiningByOrgAsync(Guid organizationId, CancellationToken ct = default) =>
        await dbContext.DiningListings.Where(x => x.OrganizationId == organizationId).OrderByDescending(x => x.CreatedAt).ToListAsync(ct);

    public async Task<(IReadOnlyList<DiningListing> Items, int TotalCount)> SearchPublishedDiningAsync(Guid? regionId, string? search, int offset, int limit, CancellationToken ct = default)
    {
        var q = dbContext.DiningListings.Where(x => x.Status == ListingStatus.Published);
        if (regionId.HasValue) q = q.Where(x => x.RegionId == regionId.Value || x.TownshipId == regionId.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var p = $"%{search}%";
            q = q.Where(x => EF.Functions.ILike(x.NameEn, p) || EF.Functions.ILike(x.NameMy, p));
        }
        return (await q.OrderByDescending(x => x.PublishedAt).Skip(offset).Take(limit).ToListAsync(ct), await q.CountAsync(ct));
    }

    public async Task<IReadOnlyList<DiningListing>> ListPendingDiningAsync(CancellationToken ct = default) =>
        await dbContext.DiningListings.Where(x => x.Status == ListingStatus.PendingReview).OrderBy(x => x.SubmittedAt).ToListAsync(ct);

    public void AddDining(DiningListing item) => dbContext.DiningListings.Add(item);
    public void UpdateDining(DiningListing item) => dbContext.DiningListings.Update(item);

    // Wellness
    public Task<WellnessListing?> GetWellnessByIdAsync(Guid id, CancellationToken ct = default) =>
        dbContext.WellnessListings.FirstOrDefaultAsync(x => x.Id == id, ct);

    public async Task<IReadOnlyList<WellnessListing>> ListWellnessByOrgAsync(Guid organizationId, CancellationToken ct = default) =>
        await dbContext.WellnessListings.Where(x => x.OrganizationId == organizationId).OrderByDescending(x => x.CreatedAt).ToListAsync(ct);

    public async Task<(IReadOnlyList<WellnessListing> Items, int TotalCount)> SearchPublishedWellnessAsync(Guid? regionId, string? search, int offset, int limit, CancellationToken ct = default)
    {
        var q = dbContext.WellnessListings.Where(x => x.Status == ListingStatus.Published);
        if (regionId.HasValue) q = q.Where(x => x.RegionId == regionId.Value || x.TownshipId == regionId.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var p = $"%{search}%";
            q = q.Where(x => EF.Functions.ILike(x.NameEn, p) || EF.Functions.ILike(x.NameMy, p));
        }
        return (await q.OrderByDescending(x => x.PublishedAt).Skip(offset).Take(limit).ToListAsync(ct), await q.CountAsync(ct));
    }

    public async Task<IReadOnlyList<WellnessListing>> ListPendingWellnessAsync(CancellationToken ct = default) =>
        await dbContext.WellnessListings.Where(x => x.Status == ListingStatus.PendingReview).OrderBy(x => x.SubmittedAt).ToListAsync(ct);

    public void AddWellness(WellnessListing item) => dbContext.WellnessListings.Add(item);
    public void UpdateWellness(WellnessListing item) => dbContext.WellnessListings.Update(item);

    // Nightlife
    public Task<NightlifeListing?> GetNightlifeByIdAsync(Guid id, CancellationToken ct = default) =>
        dbContext.NightlifeListings.FirstOrDefaultAsync(x => x.Id == id, ct);

    public async Task<IReadOnlyList<NightlifeListing>> ListNightlifeByOrgAsync(Guid organizationId, CancellationToken ct = default) =>
        await dbContext.NightlifeListings.Where(x => x.OrganizationId == organizationId).OrderByDescending(x => x.CreatedAt).ToListAsync(ct);

    public async Task<(IReadOnlyList<NightlifeListing> Items, int TotalCount)> SearchPublishedNightlifeAsync(Guid? regionId, string? search, int offset, int limit, CancellationToken ct = default)
    {
        var q = dbContext.NightlifeListings.Where(x => x.Status == ListingStatus.Published);
        if (regionId.HasValue) q = q.Where(x => x.RegionId == regionId.Value || x.TownshipId == regionId.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var p = $"%{search}%";
            q = q.Where(x => EF.Functions.ILike(x.NameEn, p) || EF.Functions.ILike(x.NameMy, p));
        }
        return (await q.OrderByDescending(x => x.PublishedAt).Skip(offset).Take(limit).ToListAsync(ct), await q.CountAsync(ct));
    }

    public async Task<IReadOnlyList<NightlifeListing>> ListPendingNightlifeAsync(CancellationToken ct = default) =>
        await dbContext.NightlifeListings.Where(x => x.Status == ListingStatus.PendingReview).OrderBy(x => x.SubmittedAt).ToListAsync(ct);

    public void AddNightlife(NightlifeListing item) => dbContext.NightlifeListings.Add(item);
    public void UpdateNightlife(NightlifeListing item) => dbContext.NightlifeListings.Update(item);

    // GroundTransport
    public Task<GroundTransportListing?> GetGroundTransportByIdAsync(Guid id, CancellationToken ct = default) =>
        dbContext.GroundTransportListings.FirstOrDefaultAsync(x => x.Id == id, ct);

    public async Task<IReadOnlyList<GroundTransportListing>> ListGroundTransportByOrgAsync(Guid organizationId, CancellationToken ct = default) =>
        await dbContext.GroundTransportListings.Where(x => x.OrganizationId == organizationId).OrderByDescending(x => x.CreatedAt).ToListAsync(ct);

    public async Task<(IReadOnlyList<GroundTransportListing> Items, int TotalCount)> SearchPublishedGroundTransportAsync(Guid? regionId, string? search, int offset, int limit, CancellationToken ct = default)
    {
        var q = dbContext.GroundTransportListings.Where(x => x.Status == ListingStatus.Published);
        if (regionId.HasValue) q = q.Where(x => x.RegionId == regionId.Value || x.TownshipId == regionId.Value || x.ServiceRegionIds.Contains(regionId.Value));
        if (!string.IsNullOrWhiteSpace(search))
        {
            var p = $"%{search}%";
            q = q.Where(x => EF.Functions.ILike(x.NameEn, p) || EF.Functions.ILike(x.NameMy, p));
        }
        return (await q.OrderByDescending(x => x.PublishedAt).Skip(offset).Take(limit).ToListAsync(ct), await q.CountAsync(ct));
    }

    public async Task<IReadOnlyList<GroundTransportListing>> ListPendingGroundTransportAsync(CancellationToken ct = default) =>
        await dbContext.GroundTransportListings.Where(x => x.Status == ListingStatus.PendingReview).OrderBy(x => x.SubmittedAt).ToListAsync(ct);

    public void AddGroundTransport(GroundTransportListing item) => dbContext.GroundTransportListings.Add(item);
    public void UpdateGroundTransport(GroundTransportListing item) => dbContext.GroundTransportListings.Update(item);

    // Retail
    public Task<RetailListing?> GetRetailByIdAsync(Guid id, CancellationToken ct = default) =>
        dbContext.RetailListings.FirstOrDefaultAsync(x => x.Id == id, ct);

    public async Task<IReadOnlyList<RetailListing>> ListRetailByOrgAsync(Guid organizationId, CancellationToken ct = default) =>
        await dbContext.RetailListings.Where(x => x.OrganizationId == organizationId).OrderByDescending(x => x.CreatedAt).ToListAsync(ct);

    public async Task<(IReadOnlyList<RetailListing> Items, int TotalCount)> SearchPublishedRetailAsync(Guid? regionId, string? search, int offset, int limit, CancellationToken ct = default)
    {
        var q = dbContext.RetailListings.Where(x => x.Status == ListingStatus.Published);
        if (regionId.HasValue) q = q.Where(x => x.RegionId == regionId.Value || x.TownshipId == regionId.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var p = $"%{search}%";
            q = q.Where(x => EF.Functions.ILike(x.NameEn, p) || EF.Functions.ILike(x.NameMy, p));
        }
        return (await q.OrderByDescending(x => x.PublishedAt).Skip(offset).Take(limit).ToListAsync(ct), await q.CountAsync(ct));
    }

    public async Task<IReadOnlyList<RetailListing>> ListPendingRetailAsync(CancellationToken ct = default) =>
        await dbContext.RetailListings.Where(x => x.Status == ListingStatus.PendingReview).OrderBy(x => x.SubmittedAt).ToListAsync(ct);

    public void AddRetail(RetailListing item) => dbContext.RetailListings.Add(item);
    public void UpdateRetail(RetailListing item) => dbContext.RetailListings.Update(item);

    // EventOrganizer
    public Task<EventOrganizerListing?> GetEventOrganizerByIdAsync(Guid id, CancellationToken ct = default) =>
        dbContext.EventOrganizerListings.FirstOrDefaultAsync(x => x.Id == id, ct);

    public async Task<IReadOnlyList<EventOrganizerListing>> ListEventOrganizerByOrgAsync(Guid organizationId, CancellationToken ct = default) =>
        await dbContext.EventOrganizerListings.Where(x => x.OrganizationId == organizationId).OrderByDescending(x => x.CreatedAt).ToListAsync(ct);

    public async Task<(IReadOnlyList<EventOrganizerListing> Items, int TotalCount)> SearchPublishedEventOrganizersAsync(Guid? regionId, string? search, int offset, int limit, CancellationToken ct = default)
    {
        var q = dbContext.EventOrganizerListings.Where(x => x.Status == ListingStatus.Published);
        if (regionId.HasValue) q = q.Where(x => x.RegionId == regionId.Value || x.TownshipId == regionId.Value || x.ServiceRegionIds.Contains(regionId.Value));
        if (!string.IsNullOrWhiteSpace(search))
        {
            var p = $"%{search}%";
            q = q.Where(x => EF.Functions.ILike(x.NameEn, p) || EF.Functions.ILike(x.NameMy, p));
        }
        return (await q.OrderByDescending(x => x.PublishedAt).Skip(offset).Take(limit).ToListAsync(ct), await q.CountAsync(ct));
    }

    public async Task<IReadOnlyList<EventOrganizerListing>> ListPendingEventOrganizersAsync(CancellationToken ct = default) =>
        await dbContext.EventOrganizerListings.Where(x => x.Status == ListingStatus.PendingReview).OrderBy(x => x.SubmittedAt).ToListAsync(ct);

    public void AddEventOrganizer(EventOrganizerListing item) => dbContext.EventOrganizerListings.Add(item);
    public void UpdateEventOrganizer(EventOrganizerListing item) => dbContext.EventOrganizerListings.Update(item);
}
