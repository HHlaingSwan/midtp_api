using System.Data;
using System.Data.Common;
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
        const string sql = """
            SELECT
                l.kind,
                l.id,
                l.organization_id,
                r.code AS region_code,
                l.name_en,
                l.name_my,
                l.status,
                l.is_featured,
                l.published_at,
                l.created_at
            FROM v_all_catalog_listings l
            LEFT JOIN regions r ON r.id = l.region_id
            WHERE (@kind::text IS NULL OR LOWER(l.kind) = LOWER(@kind::text)
                   OR (LOWER(@kind::text) = 'touroperator' AND l.kind = 'TourPackage'))
              AND (@region_id::uuid IS NULL OR l.region_id = @region_id::uuid OR l.township_id = @region_id::uuid)
              AND (@status::text IS NULL OR l.status = @status::text)
            ORDER BY l.created_at DESC
            LIMIT @limit;
            """;

        var rows = new List<CatalogExportRowDto>();
        await ExecuteReaderAsync(
            sql,
            cmd =>
            {
                AddParam(cmd, "@kind", string.IsNullOrWhiteSpace(listingKind) ? null : listingKind.Trim());
                AddParam(cmd, "@region_id", regionId);
                AddParam(cmd, "@status", status?.ToString());
                AddParam(cmd, "@limit", maxRows);
            },
            reader =>
            {
                rows.Add(new CatalogExportRowDto(
                    ListingKind: reader.GetString(0),
                    ListingId: reader.GetGuid(1),
                    OrganizationId: reader.GetGuid(2),
                    RegionCode: reader.IsDBNull(3) ? null : reader.GetString(3),
                    NameEn: reader.GetString(4),
                    NameMy: reader.GetString(5),
                    Status: reader.GetString(6),
                    IsFeatured: reader.GetBoolean(7),
                    PublishedAt: reader.IsDBNull(8) ? null : reader.GetFieldValue<DateTimeOffset>(8),
                    CreatedAt: reader.GetFieldValue<DateTimeOffset>(9)));
            },
            cancellationToken);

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

        var listingStats = orgIds.Length == 0
            ? new Dictionary<Guid, (int Total, int Published)>()
            : await LoadOrgListingCountsAsync(orgIds, regionId, cancellationToken);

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
        const string sql = """
            WITH booking_stats AS (
                SELECT
                    target_id,
                    COUNT(*)::int AS total_bookings,
                    COUNT(*) FILTER (WHERE status = 'Confirmed')::int AS confirmed_bookings,
                    COUNT(*) FILTER (WHERE status = 'Pending' AND expires_at > @now)::int AS pending_bookings,
                    COALESCE(SUM(units_or_pax) FILTER (WHERE status = 'Confirmed'), 0)::int AS total_units_or_pax,
                    COALESCE(SUM(total_amount) FILTER (WHERE status = 'Confirmed' AND UPPER(currency) = 'MMK'), 0) AS confirmed_mmk,
                    COALESCE(SUM(total_amount) FILTER (WHERE status = 'Confirmed' AND UPPER(currency) <> 'MMK'), 0) AS confirmed_usd
                FROM bookings
                WHERE organization_id = @org_id
                  AND (@from_utc::timestamptz IS NULL OR created_at >= @from_utc::timestamptz)
                  AND (@to_utc::timestamptz IS NULL OR created_at <= @to_utc::timestamptz)
                GROUP BY target_id
            ),
            enquiry_stats AS (
                SELECT
                    target_id,
                    COUNT(*)::int AS total_enquiries
                FROM enquiries
                WHERE organization_id = @org_id
                  AND (@from_utc::timestamptz IS NULL OR created_at >= @from_utc::timestamptz)
                  AND (@to_utc::timestamptz IS NULL OR created_at <= @to_utc::timestamptz)
                GROUP BY target_id
            )
            SELECT
                l.kind,
                l.id,
                l.organization_id,
                l.region_id,
                r.code AS region_code,
                r.name_en AS region_name_en,
                r.name_my AS region_name_my,
                l.name_en,
                l.name_my,
                l.status,
                l.is_featured,
                COALESCE(b.total_bookings, 0)::int,
                COALESCE(b.confirmed_bookings, 0)::int,
                COALESCE(b.pending_bookings, 0)::int,
                COALESCE(b.total_units_or_pax, 0)::int,
                COALESCE(b.confirmed_mmk, 0),
                COALESCE(b.confirmed_usd, 0),
                COALESCE(e.total_enquiries, 0)::int,
                l.published_at,
                l.created_at
            FROM v_all_catalog_listings l
            LEFT JOIN regions r ON r.id = l.region_id
            LEFT JOIN booking_stats b ON b.target_id = l.id
            LEFT JOIN enquiry_stats e ON e.target_id = l.id
            WHERE l.organization_id = @org_id
              AND (@region_id::uuid IS NULL OR l.region_id = @region_id::uuid OR l.township_id = @region_id::uuid)
            ORDER BY l.created_at DESC;
            """;

        var rows = new List<ListingPerformanceReportRowDto>();
        await ExecuteReaderAsync(
            sql,
            cmd =>
            {
                AddParam(cmd, "@org_id", organizationId);
                AddParam(cmd, "@region_id", regionId);
                AddParam(cmd, "@from_utc", fromUtc);
                AddParam(cmd, "@to_utc", toUtc);
                AddParam(cmd, "@now", now);
            },
            reader =>
            {
                rows.Add(new ListingPerformanceReportRowDto(
                    ListingKind: reader.GetString(0),
                    ListingId: reader.GetGuid(1),
                    OrganizationId: reader.GetGuid(2),
                    RegionId: reader.IsDBNull(3) ? null : reader.GetGuid(3),
                    RegionCode: reader.IsDBNull(4) ? null : reader.GetString(4),
                    RegionNameEn: reader.IsDBNull(5) ? null : reader.GetString(5),
                    RegionNameMy: reader.IsDBNull(6) ? null : reader.GetString(6),
                    NameEn: reader.GetString(7),
                    NameMy: reader.GetString(8),
                    Status: reader.GetString(9),
                    IsFeatured: reader.GetBoolean(10),
                    TotalBookings: reader.GetInt32(11),
                    ConfirmedBookings: reader.GetInt32(12),
                    PendingBookings: reader.GetInt32(13),
                    TotalUnitsOrPax: reader.GetInt32(14),
                    ConfirmedAmountMmk: reader.GetDecimal(15),
                    ConfirmedAmountUsd: reader.GetDecimal(16),
                    TotalEnquiries: reader.GetInt32(17),
                    PublishedAt: reader.IsDBNull(18) ? null : reader.GetFieldValue<DateTimeOffset>(18),
                    CreatedAt: reader.GetFieldValue<DateTimeOffset>(19)));
            },
            cancellationToken);

        return rows;
    }

    public async Task<IReadOnlyList<RegionalReportSummaryRowDto>> GetRegionalSummaryReportAsync(
        StakeholderCategory? category,
        DateTimeOffset? fromUtc,
        DateTimeOffset? toUtc,
        DateTimeOffset now,
        CancellationToken cancellationToken = default)
    {
        var categoryFilter = category?.ToString();
        var bookingServiceKind = category switch
        {
            StakeholderCategory.Accommodation => nameof(BookingServiceKind.Accommodation),
            StakeholderCategory.TourOperator => nameof(BookingServiceKind.TourPackage),
            StakeholderCategory.TourGuide => nameof(BookingServiceKind.TourGuide),
            null => null,
            _ => "__NONE__"
        };

        const string summarySql = """
            WITH filtered_listings AS (
                SELECT id, organization_id, region_id, category, status
                FROM v_all_catalog_listings
                WHERE @category::text IS NULL OR category = @category::text
            ),
            listing_rollup AS (
                SELECT
                    region_id,
                    COUNT(DISTINCT organization_id)::int AS active_providers,
                    COUNT(*)::int AS total_listings,
                    COUNT(*) FILTER (WHERE status = 'Published')::int AS published_listings,
                    COUNT(*) FILTER (WHERE status = 'PendingReview')::int AS pending_review_listings
                FROM filtered_listings
                WHERE region_id IS NOT NULL
                GROUP BY region_id
            ),
            booking_rollup AS (
                SELECT
                    COALESCE(b.region_id, fl.region_id) AS region_id,
                    COUNT(*)::int AS total_bookings,
                    COUNT(*) FILTER (WHERE b.status = 'Confirmed')::int AS confirmed_bookings,
                    COUNT(*) FILTER (WHERE b.status = 'Pending' AND b.expires_at > @now)::int AS pending_bookings,
                    COALESCE(SUM(b.units_or_pax) FILTER (WHERE b.status = 'Confirmed'), 0)::int AS total_units_or_pax,
                    COALESCE(SUM(b.total_amount) FILTER (WHERE b.status = 'Confirmed' AND UPPER(b.currency) = 'MMK'), 0) AS confirmed_mmk,
                    COALESCE(SUM(b.total_amount) FILTER (WHERE b.status = 'Confirmed' AND UPPER(b.currency) <> 'MMK'), 0) AS confirmed_usd
                FROM bookings b
                LEFT JOIN filtered_listings fl ON fl.id = b.target_id
                WHERE (@service_kind::text IS NULL OR b.service_kind = @service_kind::text)
                  AND (@from_utc::timestamptz IS NULL OR b.created_at >= @from_utc::timestamptz)
                  AND (@to_utc::timestamptz IS NULL OR b.created_at <= @to_utc::timestamptz)
                  AND COALESCE(b.region_id, fl.region_id) IS NOT NULL
                GROUP BY COALESCE(b.region_id, fl.region_id)
            ),
            enquiry_rollup AS (
                SELECT
                    fl.region_id,
                    COUNT(*)::int AS total_enquiries
                FROM enquiries e
                INNER JOIN filtered_listings fl ON fl.id = e.target_id
                WHERE (@category::text IS NULL OR e.category = @category::text)
                  AND (@from_utc::timestamptz IS NULL OR e.created_at >= @from_utc::timestamptz)
                  AND (@to_utc::timestamptz IS NULL OR e.created_at <= @to_utc::timestamptz)
                  AND fl.region_id IS NOT NULL
                GROUP BY fl.region_id
            )
            SELECT
                r.id,
                r.code,
                r.name_en,
                r.name_my,
                COALESCE(lr.active_providers, 0)::int,
                COALESCE(lr.total_listings, 0)::int,
                COALESCE(lr.published_listings, 0)::int,
                COALESCE(lr.pending_review_listings, 0)::int,
                COALESCE(br.total_bookings, 0)::int,
                COALESCE(br.confirmed_bookings, 0)::int,
                COALESCE(br.pending_bookings, 0)::int,
                COALESCE(br.total_units_or_pax, 0)::int,
                COALESCE(br.confirmed_mmk, 0),
                COALESCE(br.confirmed_usd, 0),
                COALESCE(er.total_enquiries, 0)::int
            FROM regions r
            LEFT JOIN listing_rollup lr ON lr.region_id = r.id
            LEFT JOIN booking_rollup br ON br.region_id = r.id
            LEFT JOIN enquiry_rollup er ON er.region_id = r.id
            WHERE r.level = 'StateRegion' AND r.is_active = TRUE
            ORDER BY r.sort_order, r.name_en;
            """;

        const string categorySql = """
            SELECT
                region_id,
                category,
                COUNT(*)::int AS total_listings,
                COUNT(*) FILTER (WHERE status = 'Published')::int AS published_listings
            FROM v_all_catalog_listings
            WHERE region_id IS NOT NULL
              AND (@category::text IS NULL OR category = @category::text)
            GROUP BY region_id, category;
            """;

        var breakdownLookup = new Dictionary<(Guid RegionId, string Category), (int Total, int Published)>();
        await ExecuteReaderAsync(
            categorySql,
            cmd => AddParam(cmd, "@category", categoryFilter),
            reader =>
            {
                breakdownLookup[(reader.GetGuid(0), reader.GetString(1))] = (reader.GetInt32(2), reader.GetInt32(3));
            },
            cancellationToken);

        var categoriesToInclude = category.HasValue
            ? [category.Value]
            : Enum.GetValues<StakeholderCategory>();

        var results = new List<RegionalReportSummaryRowDto>();
        await ExecuteReaderAsync(
            summarySql,
            cmd =>
            {
                AddParam(cmd, "@category", categoryFilter);
                AddParam(cmd, "@service_kind", bookingServiceKind);
                AddParam(cmd, "@from_utc", fromUtc);
                AddParam(cmd, "@to_utc", toUtc);
                AddParam(cmd, "@now", now);
            },
            reader =>
            {
                var regionId = reader.GetGuid(0);
                var catBreakdown = categoriesToInclude
                    .Select(cat =>
                    {
                        var key = cat.ToString();
                        var counts = breakdownLookup.TryGetValue((regionId, key), out var c) ? c : (Total: 0, Published: 0);
                        return new RegionalCategoryBreakdownDto(
                            Category: key,
                            TotalListings: counts.Total,
                            PublishedListings: counts.Published);
                    })
                    .ToArray();

                results.Add(new RegionalReportSummaryRowDto(
                    RegionId: regionId,
                    RegionCode: reader.GetString(1),
                    RegionNameEn: reader.GetString(2),
                    RegionNameMy: reader.GetString(3),
                    ActiveProvidersCount: reader.GetInt32(4),
                    TotalListings: reader.GetInt32(5),
                    PublishedListings: reader.GetInt32(6),
                    PendingReviewListings: reader.GetInt32(7),
                    TotalBookings: reader.GetInt32(8),
                    ConfirmedBookings: reader.GetInt32(9),
                    PendingBookings: reader.GetInt32(10),
                    TotalUnitsOrPax: reader.GetInt32(11),
                    ConfirmedAmountMmk: reader.GetDecimal(12),
                    ConfirmedAmountUsd: reader.GetDecimal(13),
                    TotalEnquiries: reader.GetInt32(14),
                    Categories: catBreakdown));
            },
            cancellationToken);

        return results;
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
        const string sql = """
            SELECT DISTINCT organization_id
            FROM v_all_catalog_listings
            WHERE (region_id = @region_id OR township_id = @region_id)
              AND (@category::text IS NULL OR category = @category::text);
            """;

        var ids = new HashSet<Guid>();
        await ExecuteReaderAsync(
            sql,
            cmd =>
            {
                AddParam(cmd, "@region_id", regionId);
                AddParam(cmd, "@category", category?.ToString());
            },
            reader => ids.Add(reader.GetGuid(0)),
            ct);

        return ids;
    }

    private async Task<Dictionary<Guid, (int Total, int Published)>> LoadOrgListingCountsAsync(
        Guid[] orgIds,
        Guid? regionId,
        CancellationToken ct)
    {
        const string sql = """
            SELECT
                organization_id,
                COUNT(*)::int AS total,
                COUNT(*) FILTER (WHERE status = 'Published')::int AS published
            FROM v_all_catalog_listings
            WHERE organization_id = ANY(@org_ids)
              AND (@region_id::uuid IS NULL OR region_id = @region_id::uuid OR township_id = @region_id::uuid)
            GROUP BY organization_id;
            """;

        var stats = new Dictionary<Guid, (int Total, int Published)>();
        await ExecuteReaderAsync(
            sql,
            cmd =>
            {
                AddParam(cmd, "@org_ids", orgIds);
                AddParam(cmd, "@region_id", regionId);
            },
            reader => stats[reader.GetGuid(0)] = (reader.GetInt32(1), reader.GetInt32(2)),
            ct);

        return stats;
    }

    private async Task<List<CategoryStatusCountDto>> LoadAllListingCountsAsync(CancellationToken ct)
    {
        const string sql = """
            SELECT kind, status, COUNT(*)::int AS cnt
            FROM v_all_catalog_listings
            GROUP BY kind, status;
            """;

        var results = new List<CategoryStatusCountDto>();
        await ExecuteReaderAsync(
            sql,
            configure: null,
            reader => results.Add(new CategoryStatusCountDto(
                reader.GetString(0),
                reader.GetString(1),
                reader.GetInt32(2))),
            ct);

        return results;
    }

    private async Task ExecuteReaderAsync(
        string sql,
        Action<DbCommand>? configure,
        Action<DbDataReader> readRow,
        CancellationToken ct)
    {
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
            configure?.Invoke(cmd);
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                readRow(reader);
            }
        }
        finally
        {
            if (shouldClose)
            {
                await conn.CloseAsync();
            }
        }
    }

    private static void AddParam(DbCommand cmd, string name, object? value)
    {
        var param = cmd.CreateParameter();
        param.ParameterName = name;
        param.Value = value ?? DBNull.Value;
        cmd.Parameters.Add(param);
    }
}
