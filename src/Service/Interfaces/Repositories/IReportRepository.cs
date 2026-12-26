using Idtp.Entity.Enums;
using Idtp.Service.Dtos.Reports;

namespace Idtp.Service.Interfaces.Repositories;

public interface IReportRepository
{
    Task<DashboardOverviewDto> GetDashboardOverviewAsync(
        DateTimeOffset now,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CatalogExportRowDto>> GetCatalogExportRowsAsync(
        string? listingKind,
        Guid? regionId,
        ListingStatus? status,
        int maxRows,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<BookingExportRowDto>> GetBookingExportRowsAsync(
        BookingServiceKind? serviceKind,
        BookingStatus? status,
        Guid? regionId,
        DateTimeOffset fromUtc,
        DateTimeOffset toUtc,
        int maxRows,
        CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<AdminBookingReportItemDto> Items, int TotalCount)> ListAdminBookingsReportAsync(
        BookingServiceKind? serviceKind,
        BookingStatus? status,
        Guid? regionId,
        Guid? organizationId,
        DateTimeOffset? fromUtc,
        DateTimeOffset? toUtc,
        DateTimeOffset now,
        int offset,
        int limit,
        CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<AdminOrganizationReportItemDto> Items, int TotalCount)> ListAdminOrganizationsReportAsync(
        StakeholderCategory? category,
        OrganizationStatus? status,
        Guid? regionId,
        string? search,
        int offset,
        int limit,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CatalogExportRowDto>> ListOrganizationListingsAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ListingPerformanceReportRowDto>> ListOrganizationListingPerformanceAsync(
        Guid organizationId,
        Guid? regionId,
        DateTimeOffset? fromUtc,
        DateTimeOffset? toUtc,
        DateTimeOffset now,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RegionalReportSummaryRowDto>> GetRegionalSummaryReportAsync(
        StakeholderCategory? category,
        DateTimeOffset? fromUtc,
        DateTimeOffset? toUtc,
        DateTimeOffset now,
        CancellationToken cancellationToken = default);

    Task<ProviderOrganizationReportDto?> GetProviderOrganizationReportAsync(
        Guid organizationId,
        Guid? regionId,
        DateTimeOffset? fromUtc,
        DateTimeOffset? toUtc,
        DateTimeOffset now,
        CancellationToken cancellationToken = default);
}
