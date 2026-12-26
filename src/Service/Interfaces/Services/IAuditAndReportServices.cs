using Idtp.Entity.Common;
using Idtp.Service.Common.Models;
using Idtp.Service.Dtos.Reports;

namespace Idtp.Service.Interfaces.Services;

public interface IAuditService
{
    void Record(
        Guid? actorUserId,
        string action,
        string entityType,
        string entityId,
        string outcome = "Succeeded",
        object? details = null,
        string? actorEmail = null,
        string? ipAddress = null,
        string? traceId = null);

    Task<Result<PagedResponse<AuditLogDto>>> ListAsync(
        Guid? actorUserId,
        string? action,
        string? entityType,
        DateTimeOffset? fromUtc,
        DateTimeOffset? toUtc,
        PaginationParams pagination,
        CancellationToken cancellationToken = default);

    Task<Result<AuditLogDto>> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<Result<CsvExportFile>> ExportCsvAsync(
        Guid? actorUserId,
        string? action,
        string? entityType,
        DateTimeOffset fromUtc,
        DateTimeOffset toUtc,
        CancellationToken cancellationToken = default);
}

public interface IAdminReportService
{
    Task<Result<DashboardOverviewDto>> GetOverviewAsync(
        CancellationToken cancellationToken = default);

    Task<Result<CsvExportFile>> ExportCatalogCsvAsync(
        string? listingKind,
        Guid? regionId,
        string? status,
        CancellationToken cancellationToken = default);

    Task<Result<CsvExportFile>> ExportBookingsCsvAsync(
        string? serviceKind,
        string? status,
        Guid? regionId,
        DateTimeOffset fromUtc,
        DateTimeOffset toUtc,
        CancellationToken cancellationToken = default);

    Task<Result<PagedResponse<AdminBookingReportItemDto>>> ListBookingsReportAsync(
        string? serviceKind,
        string? status,
        Guid? regionId,
        Guid? organizationId,
        DateTimeOffset? fromUtc,
        DateTimeOffset? toUtc,
        PaginationParams pagination,
        CancellationToken cancellationToken = default);

    Task<Result<PagedResponse<AdminOrganizationReportItemDto>>> ListOrganizationsReportAsync(
        string? category,
        string? status,
        Guid? regionId,
        string? search,
        PaginationParams pagination,
        CancellationToken cancellationToken = default);

    Task<Result<IReadOnlyList<CatalogExportRowDto>>> ListOrganizationListingsAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default);

    Task<Result<IReadOnlyList<ListingPerformanceReportRowDto>>> ListOrganizationListingPerformanceAsync(
        Guid organizationId,
        Guid? regionId,
        DateTimeOffset? fromUtc,
        DateTimeOffset? toUtc,
        CancellationToken cancellationToken = default);

    Task<Result<IReadOnlyList<RegionalReportSummaryRowDto>>> GetRegionalSummaryAsync(
        string? category,
        DateTimeOffset? fromUtc,
        DateTimeOffset? toUtc,
        CancellationToken cancellationToken = default);

    Task<Result<CsvExportFile>> ExportRegionalSummaryCsvAsync(
        string? category,
        DateTimeOffset? fromUtc,
        DateTimeOffset? toUtc,
        CancellationToken cancellationToken = default);
}

public interface IProviderReportService
{
    Task<Result<ProviderOrganizationReportDto>> GetOrganizationReportAsync(
        Guid userId,
        Guid organizationId,
        Guid? regionId,
        DateTimeOffset? fromUtc,
        DateTimeOffset? toUtc,
        CancellationToken cancellationToken = default);

    Task<Result<CsvExportFile>> ExportOrganizationReportCsvAsync(
        Guid userId,
        Guid organizationId,
        Guid? regionId,
        DateTimeOffset? fromUtc,
        DateTimeOffset? toUtc,
        CancellationToken cancellationToken = default);
}
