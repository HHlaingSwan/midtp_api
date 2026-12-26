using Idtp.Controller.Extensions;
using Idtp.Service.Common.Interfaces;
using Idtp.Service.Dtos.Reports;
using Idtp.Service.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Idtp.Controller.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/provider/organizations/{organizationId:guid}/reports")]
public sealed class ProviderReportsController(
    IProviderReportService providerReportService,
    ICurrentUser currentUser) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(ProviderOrganizationReportDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetOrganizationReport(
        Guid organizationId,
        [FromQuery(Name = "region_id")] Guid? regionId,
        [FromQuery(Name = "from_utc")] DateTimeOffset? fromUtc,
        [FromQuery(Name = "to_utc")] DateTimeOffset? toUtc,
        CancellationToken cancellationToken)
    {
        var result = await providerReportService.GetOrganizationReportAsync(
            currentUser.UserId,
            organizationId,
            regionId,
            fromUtc,
            toUtc,
            cancellationToken);

        return result.ToActionResult(this);
    }

    [HttpGet("export.csv")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ExportOrganizationReportCsv(
        Guid organizationId,
        [FromQuery(Name = "region_id")] Guid? regionId,
        [FromQuery(Name = "from_utc")] DateTimeOffset? fromUtc,
        [FromQuery(Name = "to_utc")] DateTimeOffset? toUtc,
        CancellationToken cancellationToken)
    {
        var result = await providerReportService.ExportOrganizationReportCsvAsync(
            currentUser.UserId,
            organizationId,
            regionId,
            fromUtc,
            toUtc,
            cancellationToken);

        if (result.IsFailure)
        {
            return result.ToActionResult(this);
        }

        return File(result.Value!.Content, "text/csv; charset=utf-8", result.Value.FileName);
    }
}
