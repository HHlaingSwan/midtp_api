using System.Globalization;
using Idtp.DBAccess.Context;
using Idtp.Entity.Common;
using Idtp.Entity.Enums;
using Idtp.Service.Dtos.Reports;
using Idtp.Service.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Idtp.DBAccess.Repositories;

internal sealed class ReportRepository(AppDbContext dbContext) : IReportRepository
{
    public async Task<DashboardOverviewDto> GetDashboardOverviewAsync(
        DateTimeOffset now,
        CancellationToken cancellationToken = default)
    {
        var totalUsers = await dbContext.Users.CountAsync(cancellationToken);
        var totalVerifiedOrgs = await dbContext.Organizations.CountAsync(o => o.Status == OrganizationStatus.Verified, cancellationToken);
        var totalPendingBookings = await dbContext.Bookings.CountAsync(b => b.Status == BookingStatus.Pending && b.ExpiresAt > now, cancellationToken);

        var orgCounts = await dbContext.Organizations
            .GroupBy(o => new { o.Category, o.Status })
            .Select(g => new { g.Key.Category, g.Key.Status, Count = g.Count() })
            .ToListAsync(cancellationToken);

        var orgDtos = orgCounts
            .Select(x => new CategoryStatusCountDto(x.Category.ToString(), x.Status.ToString(), x.Count))
            .OrderBy(x => x.Category)
            .ToArray();

        var listingCounts = new List<CategoryStatusCountDto>();
        await AppendListingCountsAsync("Accommodation", dbContext.Properties, listingCounts, cancellationToken);
        await AppendListingCountsAsync("TourOperator", dbContext.TourOperatorProfiles, listingCounts, cancellationToken);
        await AppendListingCountsAsync("TourPackage", dbContext.TourPackages, listingCounts, cancellationToken);
        await AppendListingCountsAsync("TourGuide", dbContext.GuideProfiles, listingCounts, cancellationToken);
        await AppendListingCountsAsync("Dining", dbContext.DiningListings, listingCounts, cancellationToken);
        await AppendListingCountsAsync("Wellness", dbContext.WellnessListings, listingCounts, cancellationToken);
        await AppendListingCountsAsync("Nightlife", dbContext.NightlifeListings, listingCounts, cancellationToken);
        await AppendListingCountsAsync("GroundTransport", dbContext.GroundTransportListings, listingCounts, cancellationToken);
        await AppendListingCountsAsync("Retail", dbContext.RetailListings, listingCounts, cancellationToken);
        await AppendListingCountsAsync("EventOrganizer", dbContext.EventOrganizerListings, listingCounts, cancellationToken);

        var totalPublished = listingCounts.Where(c => c.Status == nameof(ListingStatus.Published)).Sum(c => c.Count);
        var totalPendingReviews = listingCounts.Where(c => c.Status == nameof(ListingStatus.PendingReview)).Sum(c => c.Count);

        var bookingCounts = await dbContext.Bookings
            .GroupBy(b => new { b.ServiceKind, b.Status })
            .Select(g => new { g.Key.ServiceKind, g.Key.Status, Count = g.Count() })
            .ToListAsync(cancellationToken);

        var bookingDtos = bookingCounts
            .Select(x => new BookingStatusCountDto(x.ServiceKind.ToString(), x.Status.ToString(), x.Count))
            .OrderBy(x => x.ServiceKind)
            .ToArray();

        var twelveMonthsAgo = now.AddMonths(-11);
        var startCutoff = new DateTimeOffset(twelveMonthsAgo.Year, twelveMonthsAgo.Month, 1, 0, 0, 0, TimeSpan.Zero);

        var travelerDates = await dbContext.Users
            .Where(u => u.Audience == UserAudience.PublicUser && u.CreatedAt >= startCutoff)
            .Select(u => u.CreatedAt)
            .ToListAsync(cancellationToken);

        var monthlyTravelers = travelerDates
            .GroupBy(d => d.ToString("yyyy-MM", CultureInfo.InvariantCulture))
            .Select(g => new MonthlyCountDto(g.Key, g.Count()))
            .OrderBy(m => m.Month, StringComparer.Ordinal)
            .ToArray();

        return new DashboardOverviewDto(
            TotalUsers: totalUsers,
            TotalVerifiedOrganizations: totalVerifiedOrgs,
            TotalPublishedListings: totalPublished,
            TotalPendingReviews: totalPendingReviews,
            TotalPendingBookings: totalPendingBookings,
            OrganizationsByCategoryAndStatus: orgDtos,
            ListingsByCategoryAndStatus: listingCounts,
            BookingsByKindAndStatus: bookingDtos,
            TravelerRegistrationsByMonth: monthlyTravelers);
    }

    public async Task<IReadOnlyList<CatalogExportRowDto>> GetCatalogExportRowsAsync(
        string? listingKind,
        Guid? regionId,
        ListingStatus? status,
        int maxRows,
        CancellationToken cancellationToken = default)
    {
        var regionCodes = await dbContext.Regions
            .ToDictionaryAsync(r => r.Id, r => r.Code, cancellationToken);

        var rows = new List<CatalogExportRowDto>();

        bool Wants(string kind) =>
            string.IsNullOrWhiteSpace(listingKind) ||
            string.Equals(listingKind, kind, StringComparison.OrdinalIgnoreCase);

        if (Wants("Accommodation"))
            await AppendExportRowsAsync("Accommodation", dbContext.Properties, regionId, status, maxRows, regionCodes, rows, cancellationToken);
        if (Wants("TourPackage") && rows.Count < maxRows)
            await AppendExportRowsAsync("TourPackage", dbContext.TourPackages, regionId, status, maxRows - rows.Count, regionCodes, rows, cancellationToken);
        if (Wants("TourGuide") && rows.Count < maxRows)
            await AppendExportRowsAsync("TourGuide", dbContext.GuideProfiles, regionId, status, maxRows - rows.Count, regionCodes, rows, cancellationToken);
        if (Wants("Dining") && rows.Count < maxRows)
            await AppendExportRowsAsync("Dining", dbContext.DiningListings, regionId, status, maxRows - rows.Count, regionCodes, rows, cancellationToken);
        if (Wants("Wellness") && rows.Count < maxRows)
            await AppendExportRowsAsync("Wellness", dbContext.WellnessListings, regionId, status, maxRows - rows.Count, regionCodes, rows, cancellationToken);
        if (Wants("Nightlife") && rows.Count < maxRows)
            await AppendExportRowsAsync("Nightlife", dbContext.NightlifeListings, regionId, status, maxRows - rows.Count, regionCodes, rows, cancellationToken);
        if (Wants("GroundTransport") && rows.Count < maxRows)
            await AppendExportRowsAsync("GroundTransport", dbContext.GroundTransportListings, regionId, status, maxRows - rows.Count, regionCodes, rows, cancellationToken);
        if (Wants("Retail") && rows.Count < maxRows)
            await AppendExportRowsAsync("Retail", dbContext.RetailListings, regionId, status, maxRows - rows.Count, regionCodes, rows, cancellationToken);
        if (Wants("EventOrganizer") && rows.Count < maxRows)
            await AppendExportRowsAsync("EventOrganizer", dbContext.EventOrganizerListings, regionId, status, maxRows - rows.Count, regionCodes, rows, cancellationToken);

        return rows;
    }

    public async Task<IReadOnlyList<BookingExportRowDto>> GetBookingExportRowsAsync(
        BookingServiceKind? serviceKind,
        BookingStatus? status,
        Guid? regionId,
        DateTimeOffset fromUtc,
        DateTimeOffset toUtc,
        int maxRows,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Bookings
            .Include(b => b.Region)
            .AsSingleQuery()
            .Where(b => b.CreatedAt >= fromUtc && b.CreatedAt <= toUtc);

        if (serviceKind.HasValue)
        {
            query = query.Where(b => b.ServiceKind == serviceKind.Value);
        }

        if (status.HasValue)
        {
            query = query.Where(b => b.Status == status.Value);
        }

        if (regionId.HasValue)
        {
            query = query.Where(b => b.RegionId == regionId.Value);
        }

        var items = await query
            .OrderByDescending(b => b.CreatedAt)
            .Take(maxRows)
            .ToListAsync(cancellationToken);

        return items
            .Select(b => new BookingExportRowDto(
                b.BookingCode,
                b.Id,
                b.OrganizationId,
                b.Region?.Code,
                b.ServiceKind.ToString(),
                b.Status.ToString(),
                b.StartDate,
                b.EndDate,
                b.UnitsOrPax,
                b.TotalAmount,
                b.Currency,
                b.CreatedAt,
                b.DecidedAt))
            .ToArray();
    }

    public async Task<(IReadOnlyList<AdminBookingReportItemDto> Items, int TotalCount)> ListAdminBookingsReportAsync(
        BookingServiceKind? serviceKind,
        BookingStatus? status,
        Guid? regionId,
        Guid? organizationId,
        DateTimeOffset? fromUtc,
        DateTimeOffset? toUtc,
        DateTimeOffset now,
        int offset,
        int limit,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Bookings
            .Include(b => b.Organization)
            .Include(b => b.Region)
            .AsSingleQuery()
            .AsQueryable();

        if (serviceKind.HasValue)
        {
            query = query.Where(b => b.ServiceKind == serviceKind.Value);
        }

        if (status.HasValue)
        {
            if (status.Value == BookingStatus.Expired)
            {
                query = query.Where(b => b.Status == BookingStatus.Expired || (b.Status == BookingStatus.Pending && b.ExpiresAt <= now));
            }
            else if (status.Value == BookingStatus.Pending)
            {
                query = query.Where(b => b.Status == BookingStatus.Pending && b.ExpiresAt > now);
            }
            else
            {
                query = query.Where(b => b.Status == status.Value);
            }
        }

        if (regionId.HasValue)
        {
            query = query.Where(b => b.RegionId == regionId.Value);
        }

        if (organizationId.HasValue)
        {
            query = query.Where(b => b.OrganizationId == organizationId.Value);
        }

        if (fromUtc.HasValue)
        {
            query = query.Where(b => b.CreatedAt >= fromUtc.Value);
        }

        if (toUtc.HasValue)
        {
            query = query.Where(b => b.CreatedAt <= toUtc.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(b => b.CreatedAt)
            .Skip(offset)
            .Take(limit)
            .ToListAsync(cancellationToken);

        var dtos = items
            .Select(b => new AdminBookingReportItemDto(
                BookingId: b.Id,
                BookingCode: b.BookingCode,
                OrganizationId: b.OrganizationId,
                OrganizationNameEn: b.Organization?.LegalNameEn ?? string.Empty,
                OrganizationNameMy: b.Organization?.LegalNameMy ?? string.Empty,
                RegionId: b.RegionId,
                RegionNameEn: b.Region?.NameEn,
                RegionNameMy: b.Region?.NameMy,
                ServiceKind: b.ServiceKind.ToString(),
                Status: b.GetEffectiveStatus(now).ToString(),
                StartDate: b.StartDate,
                EndDate: b.EndDate,
                Adults: b.Adults,
                Children: b.Children,
                UnitsOrPax: b.UnitsOrPax,
                TotalAmount: b.TotalAmount,
                Currency: b.Currency,
                TravelerEmail: b.TravelerEmail,
                CreatedAt: b.CreatedAt,
                DecidedAt: b.DecidedAt))
            .ToArray();

        return (dtos, totalCount);
    }

    public async Task<(IReadOnlyList<AdminOrganizationReportItemDto> Items, int TotalCount)> ListAdminOrganizationsReportAsync(
        StakeholderCategory? category,
        OrganizationStatus? status,
        Guid? regionId,
        string? search,
        int offset,
        int limit,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Organizations
            .Include(o => o.Region)
            .AsSingleQuery()
            .AsQueryable();

        if (category.HasValue)
        {
            query = query.Where(o => o.Category == category.Value);
        }

        if (status.HasValue)
        {
            query = query.Where(o => o.Status == status.Value);
        }

        if (regionId.HasValue)
        {
            query = query.Where(o => o.RegionId == regionId.Value || o.TownshipId == regionId.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search}%";
            query = query.Where(o =>
                EF.Functions.ILike(o.LegalNameEn, pattern) ||
                EF.Functions.ILike(o.LegalNameMy, pattern));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var orgs = await query
            .OrderByDescending(o => o.CreatedAt)
            .Skip(offset)
            .Take(limit)
            .ToListAsync(cancellationToken);

        var orgIds = orgs.Select(o => o.Id).ToArray();
        var bookingStats = orgIds.Length == 0
            ? []
            : await dbContext.Bookings
                .Where(b => orgIds.Contains(b.OrganizationId))
                .GroupBy(b => b.OrganizationId)
                .Select(g => new
                {
                    OrganizationId = g.Key,
                    Total = g.Count(),
                    Confirmed = g.Count(b => b.Status == BookingStatus.Confirmed)
                })
                .ToDictionaryAsync(x => x.OrganizationId, cancellationToken);

        var listingStats = new Dictionary<Guid, (int Total, int Published)>();
        if (orgIds.Length > 0)
        {
            await AccumulateOrgListingCountsAsync(dbContext.Properties, orgIds, listingStats, cancellationToken);
            await AccumulateOrgListingCountsAsync(dbContext.TourOperatorProfiles, orgIds, listingStats, cancellationToken);
            await AccumulateOrgListingCountsAsync(dbContext.TourPackages, orgIds, listingStats, cancellationToken);
            await AccumulateOrgListingCountsAsync(dbContext.GuideProfiles, orgIds, listingStats, cancellationToken);
            await AccumulateOrgListingCountsAsync(dbContext.DiningListings, orgIds, listingStats, cancellationToken);
            await AccumulateOrgListingCountsAsync(dbContext.WellnessListings, orgIds, listingStats, cancellationToken);
            await AccumulateOrgListingCountsAsync(dbContext.NightlifeListings, orgIds, listingStats, cancellationToken);
            await AccumulateOrgListingCountsAsync(dbContext.GroundTransportListings, orgIds, listingStats, cancellationToken);
            await AccumulateOrgListingCountsAsync(dbContext.RetailListings, orgIds, listingStats, cancellationToken);
            await AccumulateOrgListingCountsAsync(dbContext.EventOrganizerListings, orgIds, listingStats, cancellationToken);
        }

        var dtos = orgs
            .Select(o =>
            {
                var lStat = listingStats.TryGetValue(o.Id, out var ls) ? ls : (Total: 0, Published: 0);
                var bStat = bookingStats.TryGetValue(o.Id, out var bs) ? (bs.Total, bs.Confirmed) : (Total: 0, Confirmed: 0);
                return new AdminOrganizationReportItemDto(
                    OrganizationId: o.Id,
                    Category: o.Category.ToString(),
                    Status: o.Status.ToString(),
                    LegalNameEn: o.LegalNameEn,
                    LegalNameMy: o.LegalNameMy,
                    RegionId: o.RegionId,
                    RegionNameEn: o.Region?.NameEn,
                    RegionNameMy: o.Region?.NameMy,
                    TotalListings: lStat.Total,
                    PublishedListings: lStat.Published,
                    TotalBookings: bStat.Total,
                    ConfirmedBookings: bStat.Confirmed,
                    CreatedAt: o.CreatedAt);
            })
            .ToArray();

        return (dtos, totalCount);
    }

    public async Task<IReadOnlyList<CatalogExportRowDto>> ListOrganizationListingsAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default)
    {
        var regionCodes = await dbContext.Regions
            .ToDictionaryAsync(r => r.Id, r => r.Code, cancellationToken);

        var rows = new List<CatalogExportRowDto>();
        await AppendOrgRowsAsync("Accommodation", dbContext.Properties, organizationId, regionCodes, rows, cancellationToken);
        await AppendOrgRowsAsync("TourOperator", dbContext.TourOperatorProfiles, organizationId, regionCodes, rows, cancellationToken);
        await AppendOrgRowsAsync("TourPackage", dbContext.TourPackages, organizationId, regionCodes, rows, cancellationToken);
        await AppendOrgRowsAsync("TourGuide", dbContext.GuideProfiles, organizationId, regionCodes, rows, cancellationToken);
        await AppendOrgRowsAsync("Dining", dbContext.DiningListings, organizationId, regionCodes, rows, cancellationToken);
        await AppendOrgRowsAsync("Wellness", dbContext.WellnessListings, organizationId, regionCodes, rows, cancellationToken);
        await AppendOrgRowsAsync("Nightlife", dbContext.NightlifeListings, organizationId, regionCodes, rows, cancellationToken);
        await AppendOrgRowsAsync("GroundTransport", dbContext.GroundTransportListings, organizationId, regionCodes, rows, cancellationToken);
        await AppendOrgRowsAsync("Retail", dbContext.RetailListings, organizationId, regionCodes, rows, cancellationToken);
        await AppendOrgRowsAsync("EventOrganizer", dbContext.EventOrganizerListings, organizationId, regionCodes, rows, cancellationToken);

        return rows.OrderByDescending(r => r.CreatedAt).ToArray();
    }

    private static async Task AccumulateOrgListingCountsAsync<T>(
        IQueryable<T> set,
        Guid[] orgIds,
        Dictionary<Guid, (int Total, int Published)> target,
        CancellationToken ct) where T : class, ICatalogListing
    {
        var grouped = await set
            .Where(x => orgIds.Contains(x.OrganizationId))
            .GroupBy(x => x.OrganizationId)
            .Select(g => new
            {
                OrganizationId = g.Key,
                Total = g.Count(),
                Published = g.Count(x => x.Status == ListingStatus.Published)
            })
            .ToListAsync(ct);

        foreach (var item in grouped)
        {
            var prev = target.TryGetValue(item.OrganizationId, out var existing) ? existing : (0, 0);
            target[item.OrganizationId] = (prev.Item1 + item.Total, prev.Item2 + item.Published);
        }
    }

    private static async Task AppendOrgRowsAsync<T>(
        string kind,
        IQueryable<T> set,
        Guid organizationId,
        Dictionary<Guid, string> regionCodes,
        List<CatalogExportRowDto> target,
        CancellationToken ct) where T : class, ICatalogListing
    {
        var rows = await set
            .Where(x => x.OrganizationId == organizationId)
            .Select(x => new
            {
                x.Id,
                x.OrganizationId,
                x.RegionId,
                x.NameEn,
                x.NameMy,
                x.Status,
                x.IsFeatured,
                x.PublishedAt,
                x.CreatedAt
            })
            .ToListAsync(ct);

        foreach (var r in rows)
        {
            var code = r.RegionId.HasValue && regionCodes.TryGetValue(r.RegionId.Value, out var c) ? c : null;
            target.Add(new CatalogExportRowDto(
                kind,
                r.Id,
                r.OrganizationId,
                code,
                r.NameEn,
                r.NameMy,
                r.Status.ToString(),
                r.IsFeatured,
                r.PublishedAt,
                r.CreatedAt));
        }
    }

    private static async Task AppendListingCountsAsync<T>(
        string label,
        IQueryable<T> set,
        List<CategoryStatusCountDto> target,
        CancellationToken ct) where T : class, ICatalogListing
    {
        var grouped = await set
            .GroupBy(x => x.Status)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToListAsync(ct);

        target.AddRange(grouped.Select(g => new CategoryStatusCountDto(label, g.Key.ToString(), g.Count)));
    }

    private static async Task AppendExportRowsAsync<T>(
        string kind,
        IQueryable<T> set,
        Guid? regionId,
        ListingStatus? status,
        int limit,
        Dictionary<Guid, string> regionCodes,
        List<CatalogExportRowDto> target,
        CancellationToken ct) where T : class, ICatalogListing
    {
        var q = set;
        if (regionId.HasValue) q = q.Where(x => x.RegionId == regionId.Value || x.TownshipId == regionId.Value);
        if (status.HasValue) q = q.Where(x => x.Status == status.Value);

        var rows = await q
            .OrderByDescending(x => x.CreatedAt)
            .Take(limit)
            .Select(x => new
            {
                x.Id,
                x.OrganizationId,
                x.RegionId,
                x.NameEn,
                x.NameMy,
                x.Status,
                x.IsFeatured,
                x.PublishedAt,
                x.CreatedAt
            })
            .ToListAsync(ct);

        foreach (var r in rows)
        {
            var code = r.RegionId.HasValue && regionCodes.TryGetValue(r.RegionId.Value, out var c) ? c : null;
            target.Add(new CatalogExportRowDto(
                kind,
                r.Id,
                r.OrganizationId,
                code,
                r.NameEn,
                r.NameMy,
                r.Status.ToString(),
                r.IsFeatured,
                r.PublishedAt,
                r.CreatedAt));
        }
    }
}
