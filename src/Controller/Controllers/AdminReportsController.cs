using Idtp.Controller.Authentication;
using Idtp.Controller.Extensions;
using Idtp.Entity.Enums;
using Idtp.Service.Common.Models;
using Idtp.Service.Dtos.Reports;
using Idtp.Service.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;

namespace Idtp.Controller.Controllers;

[ApiController]
[Route("api/v1/admin/reports")]
[RequirePermission(PlatformPermissions.ReportsView)]
public sealed class AdminReportsController(IAdminReportService reportService) : ControllerBase
{
    [HttpGet("overview")]
    [ProducesResponseType(typeof(DashboardOverviewDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetOverview(CancellationToken cancellationToken)
    {
        var result = await reportService.GetOverviewAsync(cancellationToken);
        return result.ToActionResult(this);
    }

    [HttpGet("bookings")]
    [ProducesResponseType(typeof(PagedResponse<AdminBookingReportItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ListBookingsReport(
        [FromQuery(Name = "service_kind")] string? serviceKind,
        [FromQuery] string? status,
        [FromQuery(Name = "region_id")] Guid? regionId,
        [FromQuery(Name = "organization_id")] Guid? organizationId,
        [FromQuery(Name = "from_utc")] DateTimeOffset? fromUtc,
        [FromQuery(Name = "to_utc")] DateTimeOffset? toUtc,
        [FromQuery] int? page,
        [FromQuery(Name = "page_size")] int? pageSize,
        CancellationToken cancellationToken)
    {
        var result = await reportService.ListBookingsReportAsync(
            serviceKind,
            status,
            regionId,
            organizationId,
            fromUtc,
            toUtc,
            new PaginationParams(page, pageSize),
            cancellationToken);

        return result.ToActionResult(this);
    }

    [HttpGet("organizations")]
    [ProducesResponseType(typeof(PagedResponse<AdminOrganizationReportItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ListOrganizationsReport(
        [FromQuery] string? category,
        [FromQuery] string? status,
        [FromQuery(Name = "region_id")] Guid? regionId,
        [FromQuery] string? search,
        [FromQuery] int? page,
        [FromQuery(Name = "page_size")] int? pageSize,
        CancellationToken cancellationToken)
    {
        var result = await reportService.ListOrganizationsReportAsync(
            category,
            status,
            regionId,
            search,
            new PaginationParams(page, pageSize),
            cancellationToken);

        return result.ToActionResult(this);
    }

    [HttpGet("regions")]
    [ProducesResponseType(typeof(IReadOnlyList<RegionalReportSummaryRowDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetRegionalSummary(
        [FromQuery] string? category,
        [FromQuery(Name = "from_utc")] DateTimeOffset? fromUtc,
        [FromQuery(Name = "to_utc")] DateTimeOffset? toUtc,
        CancellationToken cancellationToken)
    {
        var result = await reportService.GetRegionalSummaryAsync(category, fromUtc, toUtc, cancellationToken);
        return result.ToActionResult(this);
    }

    [HttpGet("regions/export.csv")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ExportRegionalSummaryCsv(
        [FromQuery] string? category,
        [FromQuery(Name = "from_utc")] DateTimeOffset? fromUtc,
        [FromQuery(Name = "to_utc")] DateTimeOffset? toUtc,
        CancellationToken cancellationToken)
    {
        var result = await reportService.ExportRegionalSummaryCsvAsync(category, fromUtc, toUtc, cancellationToken);
        if (result.IsFailure)
        {
            return result.ToActionResult(this);
        }

        return File(result.Value!.Content, "text/csv; charset=utf-8", result.Value.FileName);
    }

    [HttpGet("organizations/{organizationId:guid}/listings")]
    [ProducesResponseType(typeof(IReadOnlyList<ListingPerformanceReportRowDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListOrganizationListings(
        Guid organizationId,
        [FromQuery(Name = "region_id")] Guid? regionId,
        [FromQuery(Name = "from_utc")] DateTimeOffset? fromUtc,
        [FromQuery(Name = "to_utc")] DateTimeOffset? toUtc,
        CancellationToken cancellationToken)
    {
        var result = await reportService.ListOrganizationListingPerformanceAsync(
            organizationId,
            regionId,
            fromUtc,
            toUtc,
            cancellationToken);
        return result.ToActionResult(this);
    }

    [HttpGet("catalog/export.csv")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ExportCatalogCsv(
        [FromQuery(Name = "listing_kind")] string? listingKind,
        [FromQuery(Name = "region_id")] Guid? regionId,
        [FromQuery] string? status,
        CancellationToken cancellationToken)
    {
        var result = await reportService.ExportCatalogCsvAsync(listingKind, regionId, status, cancellationToken);
        if (result.IsFailure)
        {
            return result.ToActionResult(this);
        }

        return File(result.Value!.Content, "text/csv; charset=utf-8", result.Value.FileName);
    }

    [HttpGet("bookings/export.csv")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ExportBookingsCsv(
        [FromQuery(Name = "from_utc")] DateTimeOffset fromUtc,
        [FromQuery(Name = "to_utc")] DateTimeOffset toUtc,
        [FromQuery(Name = "service_kind")] string? serviceKind = null,
        [FromQuery] string? status = null,
        [FromQuery(Name = "region_id")] Guid? regionId = null,
        CancellationToken cancellationToken = default)
    {
        var result = await reportService.ExportBookingsCsvAsync(serviceKind, status, regionId, fromUtc, toUtc, cancellationToken);
        if (result.IsFailure)
        {
            return result.ToActionResult(this);
        }

        return File(result.Value!.Content, "text/csv; charset=utf-8", result.Value.FileName);
    }
}
