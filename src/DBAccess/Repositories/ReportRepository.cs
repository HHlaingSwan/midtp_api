using System.Data;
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
    private sealed record RawListingRow(
        string Kind,
        StakeholderCategory Category,
        Guid Id,
        Guid OrganizationId,
        Guid? RegionId,
        Guid? TownshipId,
        string NameEn,
        string NameMy,
        ListingStatus Status,
        bool IsFeatured,
        DateTimeOffset? PublishedAt,
        DateTimeOffset CreatedAt);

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

        // Single UNION ALL query across all 10 catalog tables over a scoped 'await using' DbCommand
        var listingCounts = await LoadAllListingCountsAsync(cancellationToken);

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
        if ((Wants("TourPackage") || Wants("TourOperator")) && rows.Count < maxRows)
            await AppendExportRowsAsync("TourPackage", dbContext.TourPackages, regionId, status, maxRows - rows.Count, regionCodes, rows, cancellationToken);
        if (Wants("TourOperator") && rows.Count < maxRows)
            await AppendExportRowsAsync("TourOperator", dbContext.TourOperatorProfiles, regionId, status, maxRows - rows.Count, regionCodes, rows, cancellationToken);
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
            var rId = regionId.Value;
            var orgIdsWithListingInRegion = await FindOrganizationIdsWithListingInRegionAsync(rId, category, cancellationToken);
            query = query.Where(o =>
                o.RegionId == rId ||
                o.TownshipId == rId ||
                orgIdsWithListingInRegion.Contains(o.Id));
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
        var bookingsQuery = dbContext.Bookings.Where(b => orgIds.Contains(b.OrganizationId));
        if (regionId.HasValue)
        {
            bookingsQuery = bookingsQuery.Where(b => b.RegionId == regionId.Value);
        }

        var bookingStats = orgIds.Length == 0
            ? []
            : await bookingsQuery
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
            await AccumulateOrgListingCountsAsync(dbContext.Properties, orgIds, regionId, listingStats, cancellationToken);
            await AccumulateOrgListingCountsAsync(dbContext.TourOperatorProfiles, orgIds, regionId, listingStats, cancellationToken);
            await AccumulateOrgListingCountsAsync(dbContext.TourPackages, orgIds, regionId, listingStats, cancellationToken);
            await AccumulateOrgListingCountsAsync(dbContext.GuideProfiles, orgIds, regionId, listingStats, cancellationToken);
            await AccumulateOrgListingCountsAsync(dbContext.DiningListings, orgIds, regionId, listingStats, cancellationToken);
            await AccumulateOrgListingCountsAsync(dbContext.WellnessListings, orgIds, regionId, listingStats, cancellationToken);
            await AccumulateOrgListingCountsAsync(dbContext.NightlifeListings, orgIds, regionId, listingStats, cancellationToken);
            await AccumulateOrgListingCountsAsync(dbContext.GroundTransportListings, orgIds, regionId, listingStats, cancellationToken);
            await AccumulateOrgListingCountsAsync(dbContext.RetailListings, orgIds, regionId, listingStats, cancellationToken);
            await AccumulateOrgListingCountsAsync(dbContext.EventOrganizerListings, orgIds, regionId, listingStats, cancellationToken);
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
        var perfRows = await ListOrganizationListingPerformanceAsync(
            organizationId,
            regionId: null,
            fromUtc: null,
            toUtc: null,
            now: DateTimeOffset.UtcNow,
            cancellationToken: cancellationToken);

        return perfRows
            .Select(r => new CatalogExportRowDto(
                r.ListingKind,
                r.ListingId,
                r.OrganizationId,
                r.RegionCode,
                r.NameEn,
                r.NameMy,
                r.Status,
                r.IsFeatured,
                r.PublishedAt,
                r.CreatedAt))
            .ToArray();
    }

    public async Task<IReadOnlyList<ListingPerformanceReportRowDto>> ListOrganizationListingPerformanceAsync(
        Guid organizationId,
        Guid? regionId,
        DateTimeOffset? fromUtc,
        DateTimeOffset? toUtc,
        DateTimeOffset now,
        CancellationToken cancellationToken = default)
    {
        var regions = await dbContext.Regions
            .Select(r => new { r.Id, r.Code, r.NameEn, r.NameMy })
            .ToDictionaryAsync(r => r.Id, cancellationToken);

        var rawListings = new List<RawListingRow>();
        await AppendRawListingsAsync("Accommodation", StakeholderCategory.Accommodation, dbContext.Properties, organizationId, regionId, rawListings, cancellationToken);
        await AppendRawListingsAsync("TourOperator", StakeholderCategory.TourOperator, dbContext.TourOperatorProfiles, organizationId, regionId, rawListings, cancellationToken);
        await AppendRawListingsAsync("TourPackage", StakeholderCategory.TourOperator, dbContext.TourPackages, organizationId, regionId, rawListings, cancellationToken);
        await AppendRawListingsAsync("TourGuide", StakeholderCategory.TourGuide, dbContext.GuideProfiles, organizationId, regionId, rawListings, cancellationToken);
        await AppendRawListingsAsync("Dining", StakeholderCategory.Dining, dbContext.DiningListings, organizationId, regionId, rawListings, cancellationToken);
        await AppendRawListingsAsync("Wellness", StakeholderCategory.Wellness, dbContext.WellnessListings, organizationId, regionId, rawListings, cancellationToken);
        await AppendRawListingsAsync("Nightlife", StakeholderCategory.Nightlife, dbContext.NightlifeListings, organizationId, regionId, rawListings, cancellationToken);
        await AppendRawListingsAsync("GroundTransport", StakeholderCategory.GroundTransport, dbContext.GroundTransportListings, organizationId, regionId, rawListings, cancellationToken);
        await AppendRawListingsAsync("Retail", StakeholderCategory.Retail, dbContext.RetailListings, organizationId, regionId, rawListings, cancellationToken);
        await AppendRawListingsAsync("EventOrganizer", StakeholderCategory.EventOrganizer, dbContext.EventOrganizerListings, organizationId, regionId, rawListings, cancellationToken);

        if (rawListings.Count == 0)
        {
            return [];
        }

        var bookingsQuery = dbContext.Bookings.Where(b => b.OrganizationId == organizationId);
        if (fromUtc.HasValue) bookingsQuery = bookingsQuery.Where(b => b.CreatedAt >= fromUtc.Value);
        if (toUtc.HasValue) bookingsQuery = bookingsQuery.Where(b => b.CreatedAt <= toUtc.Value);

        var bookings = await bookingsQuery
            .Select(b => new
            {
                b.TargetId,
                b.Status,
                b.ExpiresAt,
                b.UnitsOrPax,
                b.TotalAmount,
                b.Currency
            })
            .ToListAsync(cancellationToken);

        var bookingsByTarget = bookings
            .GroupBy(b => b.TargetId)
            .ToDictionary(g => g.Key, g => g.ToArray());

        var enquiriesQuery = dbContext.Enquiries.Where(e => e.OrganizationId == organizationId);
        if (fromUtc.HasValue) enquiriesQuery = enquiriesQuery.Where(e => e.CreatedAt >= fromUtc.Value);
        if (toUtc.HasValue) enquiriesQuery = enquiriesQuery.Where(e => e.CreatedAt <= toUtc.Value);

        var enquiryCounts = await enquiriesQuery
            .GroupBy(e => e.TargetId)
            .Select(g => new { TargetId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.TargetId, x => x.Count, cancellationToken);

        return rawListings
            .OrderByDescending(r => r.CreatedAt)
            .Select(r =>
            {
                var reg = r.RegionId.HasValue && regions.TryGetValue(r.RegionId.Value, out var rg) ? rg : null;
                var bList = bookingsByTarget.TryGetValue(r.Id, out var bl) ? bl : [];
                var confirmed = bList.Where(b => b.Status == BookingStatus.Confirmed).ToArray();
                var pending = bList.Count(b => b.Status == BookingStatus.Pending && b.ExpiresAt > now);
                var pax = confirmed.Sum(b => b.UnitsOrPax);
                var mmk = confirmed.Where(b => string.Equals(b.Currency, "MMK", StringComparison.OrdinalIgnoreCase)).Sum(b => b.TotalAmount);
                var usd = confirmed.Where(b => !string.Equals(b.Currency, "MMK", StringComparison.OrdinalIgnoreCase)).Sum(b => b.TotalAmount);
                var eqCount = enquiryCounts.TryGetValue(r.Id, out var ec) ? ec : 0;

                return new ListingPerformanceReportRowDto(
                    ListingKind: r.Kind,
                    ListingId: r.Id,
                    OrganizationId: r.OrganizationId,
                    RegionId: r.RegionId,
                    RegionCode: reg?.Code,
                    RegionNameEn: reg?.NameEn,
                    RegionNameMy: reg?.NameMy,
                    NameEn: r.NameEn,
                    NameMy: r.NameMy,
                    Status: r.Status.ToString(),
                    IsFeatured: r.IsFeatured,
                    TotalBookings: bList.Length,
                    ConfirmedBookings: confirmed.Length,
                    PendingBookings: pending,
                    TotalUnitsOrPax: pax,
                    ConfirmedAmountMmk: mmk,
                    ConfirmedAmountUsd: usd,
                    TotalEnquiries: eqCount,
                    PublishedAt: r.PublishedAt,
                    CreatedAt: r.CreatedAt);
            })
            .ToArray();
    }

    public async Task<IReadOnlyList<RegionalReportSummaryRowDto>> GetRegionalSummaryReportAsync(
        StakeholderCategory? category,
        DateTimeOffset? fromUtc,
        DateTimeOffset? toUtc,
        DateTimeOffset now,
        CancellationToken cancellationToken = default)
    {
        var stateRegions = await dbContext.Regions
            .Where(r => r.Level == RegionLevel.StateRegion && r.IsActive)
            .OrderBy(r => r.SortOrder)
            .ThenBy(r => r.NameEn)
            .Select(r => new { r.Id, r.Code, r.NameEn, r.NameMy })
            .ToListAsync(cancellationToken);

        var rawListings = new List<RawListingRow>();
        bool IncludeCategory(StakeholderCategory c) => !category.HasValue || category.Value == c;

        if (IncludeCategory(StakeholderCategory.Accommodation))
            await AppendRawListingsAsync("Accommodation", StakeholderCategory.Accommodation, dbContext.Properties, null, null, rawListings, cancellationToken);
        if (IncludeCategory(StakeholderCategory.TourOperator))
        {
            await AppendRawListingsAsync("TourOperator", StakeholderCategory.TourOperator, dbContext.TourOperatorProfiles, null, null, rawListings, cancellationToken);
            await AppendRawListingsAsync("TourPackage", StakeholderCategory.TourOperator, dbContext.TourPackages, null, null, rawListings, cancellationToken);
        }
        if (IncludeCategory(StakeholderCategory.TourGuide))
            await AppendRawListingsAsync("TourGuide", StakeholderCategory.TourGuide, dbContext.GuideProfiles, null, null, rawListings, cancellationToken);
        if (IncludeCategory(StakeholderCategory.Dining))
            await AppendRawListingsAsync("Dining", StakeholderCategory.Dining, dbContext.DiningListings, null, null, rawListings, cancellationToken);
        if (IncludeCategory(StakeholderCategory.Wellness))
            await AppendRawListingsAsync("Wellness", StakeholderCategory.Wellness, dbContext.WellnessListings, null, null, rawListings, cancellationToken);
        if (IncludeCategory(StakeholderCategory.Nightlife))
            await AppendRawListingsAsync("Nightlife", StakeholderCategory.Nightlife, dbContext.NightlifeListings, null, null, rawListings, cancellationToken);
        if (IncludeCategory(StakeholderCategory.GroundTransport))
            await AppendRawListingsAsync("GroundTransport", StakeholderCategory.GroundTransport, dbContext.GroundTransportListings, null, null, rawListings, cancellationToken);
        if (IncludeCategory(StakeholderCategory.Retail))
            await AppendRawListingsAsync("Retail", StakeholderCategory.Retail, dbContext.RetailListings, null, null, rawListings, cancellationToken);
        if (IncludeCategory(StakeholderCategory.EventOrganizer))
            await AppendRawListingsAsync("EventOrganizer", StakeholderCategory.EventOrganizer, dbContext.EventOrganizerListings, null, null, rawListings, cancellationToken);

        var listingRegionById = rawListings
            .Where(l => l.RegionId.HasValue)
            .ToDictionary(l => l.Id, l => l.RegionId!.Value);

        var bookingsQuery = dbContext.Bookings.AsQueryable();
        if (category.HasValue)
        {
            if (category.Value == StakeholderCategory.Accommodation)
                bookingsQuery = bookingsQuery.Where(b => b.ServiceKind == BookingServiceKind.Accommodation);
            else if (category.Value == StakeholderCategory.TourOperator)
                bookingsQuery = bookingsQuery.Where(b => b.ServiceKind == BookingServiceKind.TourPackage);
            else if (category.Value == StakeholderCategory.TourGuide)
                bookingsQuery = bookingsQuery.Where(b => b.ServiceKind == BookingServiceKind.TourGuide);
            else
                bookingsQuery = bookingsQuery.Where(_ => false);
        }
        if (fromUtc.HasValue) bookingsQuery = bookingsQuery.Where(b => b.CreatedAt >= fromUtc.Value);
        if (toUtc.HasValue) bookingsQuery = bookingsQuery.Where(b => b.CreatedAt <= toUtc.Value);

        var bookings = await bookingsQuery
            .Select(b => new
            {
                b.RegionId,
                b.TargetId,
                b.Status,
                b.ExpiresAt,
                b.UnitsOrPax,
                b.TotalAmount,
                b.Currency
            })
            .ToListAsync(cancellationToken);

        var enquiriesQuery = dbContext.Enquiries.AsQueryable();
        if (category.HasValue) enquiriesQuery = enquiriesQuery.Where(e => e.Category == category.Value);
        if (fromUtc.HasValue) enquiriesQuery = enquiriesQuery.Where(e => e.CreatedAt >= fromUtc.Value);
        if (toUtc.HasValue) enquiriesQuery = enquiriesQuery.Where(e => e.CreatedAt <= toUtc.Value);

        var enquiries = await enquiriesQuery
            .Select(e => new { e.TargetId })
            .ToListAsync(cancellationToken);

        var enquiriesByRegion = enquiries
            .Select(e => listingRegionById.TryGetValue(e.TargetId, out var rId) ? (Guid?)rId : null)
            .Where(rId => rId.HasValue)
            .GroupBy(rId => rId!.Value)
            .ToDictionary(g => g.Key, g => g.Count());

        var listingsByRegion = rawListings
            .Where(l => l.RegionId.HasValue)
            .GroupBy(l => l.RegionId!.Value)
            .ToDictionary(g => g.Key, g => g.ToArray());

        var bookingsByRegion = bookings
            .Select(b =>
            {
                var rId = b.RegionId ?? (listingRegionById.TryGetValue(b.TargetId, out var fallback) ? fallback : (Guid?)null);
                return new { RegionId = rId, Booking = b };
            })
            .Where(x => x.RegionId.HasValue)
            .GroupBy(x => x.RegionId!.Value)
            .ToDictionary(g => g.Key, g => g.Select(x => x.Booking).ToArray());

        var allCategories = Enum.GetValues<StakeholderCategory>();

        return stateRegions
            .Select(reg =>
            {
                var rListings = listingsByRegion.TryGetValue(reg.Id, out var rl) ? rl : [];
                var rBookings = bookingsByRegion.TryGetValue(reg.Id, out var rb) ? rb : [];
                var confirmed = rBookings.Where(b => b.Status == BookingStatus.Confirmed).ToArray();
                var pendingBookings = rBookings.Count(b => b.Status == BookingStatus.Pending && b.ExpiresAt > now);
                var pax = confirmed.Sum(b => b.UnitsOrPax);
                var mmk = confirmed.Where(b => string.Equals(b.Currency, "MMK", StringComparison.OrdinalIgnoreCase)).Sum(b => b.TotalAmount);
                var usd = confirmed.Where(b => !string.Equals(b.Currency, "MMK", StringComparison.OrdinalIgnoreCase)).Sum(b => b.TotalAmount);
                var eqCount = enquiriesByRegion.TryGetValue(reg.Id, out var ec) ? ec : 0;

                var catBreakdown = (category.HasValue ? [category.Value] : allCategories)
                    .Select(cat =>
                    {
                        var catRows = rListings.Where(x => x.Category == cat).ToArray();
                        return new RegionalCategoryBreakdownDto(
                            Category: cat.ToString(),
                            TotalListings: catRows.Length,
                            PublishedListings: catRows.Count(x => x.Status == ListingStatus.Published));
                    })
                    .ToArray();

                return new RegionalReportSummaryRowDto(
                    RegionId: reg.Id,
                    RegionCode: reg.Code,
                    RegionNameEn: reg.NameEn,
                    RegionNameMy: reg.NameMy,
                    ActiveProvidersCount: rListings.Select(l => l.OrganizationId).Distinct().Count(),
                    TotalListings: rListings.Length,
                    PublishedListings: rListings.Count(l => l.Status == ListingStatus.Published),
                    PendingReviewListings: rListings.Count(l => l.Status == ListingStatus.PendingReview),
                    TotalBookings: rBookings.Length,
                    ConfirmedBookings: confirmed.Length,
                    PendingBookings: pendingBookings,
                    TotalUnitsOrPax: pax,
                    ConfirmedAmountMmk: mmk,
                    ConfirmedAmountUsd: usd,
                    TotalEnquiries: eqCount,
                    Categories: catBreakdown);
            })
            .ToArray();
    }

    public async Task<ProviderOrganizationReportDto?> GetProviderOrganizationReportAsync(
        Guid organizationId,
        Guid? regionId,
        DateTimeOffset? fromUtc,
        DateTimeOffset? toUtc,
        DateTimeOffset now,
        CancellationToken cancellationToken = default)
    {
        var org = await dbContext.Organizations
            .Where(o => o.Id == organizationId)
            .Select(o => new { o.Id, o.Category, o.LegalNameEn, o.LegalNameMy })
            .FirstOrDefaultAsync(cancellationToken);

        if (org is null)
        {
            return null;
        }

        var listingRows = await ListOrganizationListingPerformanceAsync(
            organizationId,
            regionId,
            fromUtc,
            toUtc,
            now,
            cancellationToken);

        var openEnquiriesQuery = dbContext.Enquiries
            .Where(e => e.OrganizationId == organizationId && e.Status == EnquiryStatus.Open);
        if (fromUtc.HasValue) openEnquiriesQuery = openEnquiriesQuery.Where(e => e.CreatedAt >= fromUtc.Value);
        if (toUtc.HasValue) openEnquiriesQuery = openEnquiriesQuery.Where(e => e.CreatedAt <= toUtc.Value);
        var openEnquiries = await openEnquiriesQuery.CountAsync(cancellationToken);

        var regionRollups = listingRows
            .GroupBy(r => new
            {
                r.RegionId,
                r.RegionCode,
                NameEn = r.RegionNameEn ?? "Unassigned",
                NameMy = r.RegionNameMy ?? "ဒေသ မသတ်မှတ်ရသေး"
            })
            .Select(g => new ProviderRegionRollupDto(
                RegionId: g.Key.RegionId,
                RegionCode: g.Key.RegionCode,
                RegionNameEn: g.Key.NameEn,
                RegionNameMy: g.Key.NameMy,
                TotalListings: g.Count(),
                PublishedListings: g.Count(x => x.Status == nameof(ListingStatus.Published)),
                TotalBookings: g.Sum(x => x.TotalBookings),
                ConfirmedBookings: g.Sum(x => x.ConfirmedBookings),
                TotalUnitsOrPax: g.Sum(x => x.TotalUnitsOrPax),
                ConfirmedAmountMmk: g.Sum(x => x.ConfirmedAmountMmk),
                ConfirmedAmountUsd: g.Sum(x => x.ConfirmedAmountUsd),
                TotalEnquiries: g.Sum(x => x.TotalEnquiries)))
            .OrderByDescending(r => r.TotalListings)
            .ThenBy(r => r.RegionNameEn, StringComparer.Ordinal)
            .ToArray();

        return new ProviderOrganizationReportDto(
            OrganizationId: org.Id,
            Category: org.Category.ToString(),
            LegalNameEn: org.LegalNameEn,
            LegalNameMy: org.LegalNameMy,
            TotalListings: listingRows.Count,
            PublishedListings: listingRows.Count(x => x.Status == nameof(ListingStatus.Published)),
            PendingReviewListings: listingRows.Count(x => x.Status == nameof(ListingStatus.PendingReview)),
            TotalBookings: listingRows.Sum(x => x.TotalBookings),
            ConfirmedBookings: listingRows.Sum(x => x.ConfirmedBookings),
            PendingBookings: listingRows.Sum(x => x.PendingBookings),
            TotalUnitsOrPax: listingRows.Sum(x => x.TotalUnitsOrPax),
            ConfirmedAmountMmk: listingRows.Sum(x => x.ConfirmedAmountMmk),
            ConfirmedAmountUsd: listingRows.Sum(x => x.ConfirmedAmountUsd),
            TotalEnquiries: listingRows.Sum(x => x.TotalEnquiries),
            OpenEnquiries: openEnquiries,
            Regions: regionRollups,
            Listings: listingRows);
    }

    private async Task<HashSet<Guid>> FindOrganizationIdsWithListingInRegionAsync(
        Guid regionId,
        StakeholderCategory? category,
        CancellationToken ct)
    {
        var ids = new HashSet<Guid>();
        bool Wants(StakeholderCategory c) => !category.HasValue || category.Value == c;

        if (Wants(StakeholderCategory.Accommodation))
            await AddMatchingOrgIdsAsync(dbContext.Properties, regionId, ids, ct);
        if (Wants(StakeholderCategory.TourOperator))
        {
            await AddMatchingOrgIdsAsync(dbContext.TourOperatorProfiles, regionId, ids, ct);
            await AddMatchingOrgIdsAsync(dbContext.TourPackages, regionId, ids, ct);
        }
        if (Wants(StakeholderCategory.TourGuide))
            await AddMatchingOrgIdsAsync(dbContext.GuideProfiles, regionId, ids, ct);
        if (Wants(StakeholderCategory.Dining))
            await AddMatchingOrgIdsAsync(dbContext.DiningListings, regionId, ids, ct);
        if (Wants(StakeholderCategory.Wellness))
            await AddMatchingOrgIdsAsync(dbContext.WellnessListings, regionId, ids, ct);
        if (Wants(StakeholderCategory.Nightlife))
            await AddMatchingOrgIdsAsync(dbContext.NightlifeListings, regionId, ids, ct);
        if (Wants(StakeholderCategory.GroundTransport))
            await AddMatchingOrgIdsAsync(dbContext.GroundTransportListings, regionId, ids, ct);
        if (Wants(StakeholderCategory.Retail))
            await AddMatchingOrgIdsAsync(dbContext.RetailListings, regionId, ids, ct);
        if (Wants(StakeholderCategory.EventOrganizer))
            await AddMatchingOrgIdsAsync(dbContext.EventOrganizerListings, regionId, ids, ct);

        return ids;
    }

    private static async Task AddMatchingOrgIdsAsync<T>(
        IQueryable<T> set,
        Guid regionId,
        HashSet<Guid> target,
        CancellationToken ct) where T : class, ICatalogListing
    {
        var matched = await set
            .Where(x => x.RegionId == regionId || x.TownshipId == regionId)
            .Select(x => x.OrganizationId)
            .Distinct()
            .ToListAsync(ct);

        foreach (var id in matched)
        {
            target.Add(id);
        }
    }

    private static async Task AccumulateOrgListingCountsAsync<T>(
        IQueryable<T> set,
        Guid[] orgIds,
        Guid? regionId,
        Dictionary<Guid, (int Total, int Published)> target,
        CancellationToken ct) where T : class, ICatalogListing
    {
        var q = set.Where(x => orgIds.Contains(x.OrganizationId));
        if (regionId.HasValue)
        {
            var rId = regionId.Value;
            q = q.Where(x => x.RegionId == rId || x.TownshipId == rId);
        }

        var grouped = await q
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

    private async Task<List<CategoryStatusCountDto>> LoadAllListingCountsAsync(CancellationToken ct)
    {
        const string sql = """
            SELECT 'Accommodation' AS kind, status, COUNT(*)::int AS cnt FROM properties GROUP BY status
            UNION ALL
            SELECT 'TourOperator', status, COUNT(*)::int FROM tour_operator_profiles GROUP BY status
            UNION ALL
            SELECT 'TourPackage', status, COUNT(*)::int FROM tour_packages GROUP BY status
            UNION ALL
            SELECT 'TourGuide', status, COUNT(*)::int FROM guide_profiles GROUP BY status
            UNION ALL
            SELECT 'Dining', status, COUNT(*)::int FROM dining_listings GROUP BY status
            UNION ALL
            SELECT 'Wellness', status, COUNT(*)::int FROM wellness_listings GROUP BY status
            UNION ALL
            SELECT 'Nightlife', status, COUNT(*)::int FROM nightlife_listings GROUP BY status
            UNION ALL
            SELECT 'GroundTransport', status, COUNT(*)::int FROM ground_transport_listings GROUP BY status
            UNION ALL
            SELECT 'Retail', status, COUNT(*)::int FROM retail_listings GROUP BY status
            UNION ALL
            SELECT 'EventOrganizer', status, COUNT(*)::int FROM event_organizer_listings GROUP BY status;
            """;

        var results = new List<CategoryStatusCountDto>();
        var conn = dbContext.Database.GetDbConnection();
        var shouldClose = conn.State != ConnectionState.Open;
        if (shouldClose)
        {
            await conn.OpenAsync(ct);
        }

        try
        {
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = sql;
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                results.Add(new CategoryStatusCountDto(
                    reader.GetString(0),
                    reader.GetString(1),
                    reader.GetInt32(2)));
            }
        }
        finally
        {
            if (shouldClose)
            {
                await conn.CloseAsync();
            }
        }

        return results;
    }

    private static async Task AppendRawListingsAsync<T>(
        string kind,
        StakeholderCategory category,
        IQueryable<T> set,
        Guid? organizationId,
        Guid? regionId,
        List<RawListingRow> target,
        CancellationToken ct) where T : class, ICatalogListing
    {
        var q = set;
        if (organizationId.HasValue)
        {
            q = q.Where(x => x.OrganizationId == organizationId.Value);
        }
        if (regionId.HasValue)
        {
            var rId = regionId.Value;
            q = q.Where(x => x.RegionId == rId || x.TownshipId == rId);
        }

        var rows = await q
            .Select(x => new RawListingRow(
                kind,
                category,
                x.Id,
                x.OrganizationId,
                x.RegionId,
                x.TownshipId,
                x.NameEn,
                x.NameMy,
                x.Status,
                x.IsFeatured,
                x.PublishedAt,
                x.CreatedAt))
            .ToListAsync(ct);

        target.AddRange(rows);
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
