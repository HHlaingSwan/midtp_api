using Idtp.Controller.Authentication;
using Idtp.Controller.Extensions;
using Idtp.Controller.Filters;
using Idtp.Controller.Options;
using Idtp.Entity.Enums;
using Idtp.Service.Common.Interfaces;
using Idtp.Service.Common.Models;
using Idtp.Service.Dtos.Organizations;
using Idtp.Service.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Idtp.Controller.Controllers;

[ApiController]
[Idempotent]
[Route("api/v1/admin/organizations")]
[RequirePermission(PlatformPermissions.OrganizationsManage)]
public sealed class AdminOrganizationsController(
    IAdminOrganizationService adminOrganizationService,
    IAdminHotelImportService adminHotelImportService,
    ICurrentUser currentUser) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<OrganizationSummaryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ListOrganizations(
        [FromQuery] string? category,
        [FromQuery] string? status,
        [FromQuery(Name = "region_id")] Guid? regionId,
        [FromQuery] string? search,
        [FromQuery] int? page,
        [FromQuery(Name = "page_size")] int? pageSize,
        CancellationToken cancellationToken)
    {
        var result = await adminOrganizationService.ListOrganizationsAsync(
            category,
            status,
            regionId,
            search,
            new PaginationParams(page, pageSize),
            cancellationToken);

        return result.ToActionResult(this);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(OrganizationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetOrganizationById(Guid id, CancellationToken cancellationToken)
    {
        var result = await adminOrganizationService.GetOrganizationByIdAsync(id, cancellationToken);
        return result.ToActionResult(this);
    }

    [HttpPost]
    [Idempotent(Required = true)]
    [ProducesResponseType(typeof(MutationResultDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateOrganization(
        [FromBody] CreateAdminOrganizationRequest request,
        CancellationToken cancellationToken)
    {
        var result = await adminOrganizationService.CreateOrganizationAsync(currentUser, request, cancellationToken);
        return result.ToCreatedResult(this, created => $"/api/v1/admin/organizations/{created.Id}", "Business organization registered successfully.");
    }

    [HttpPatch("{id:guid}")]
    [ProducesResponseType(typeof(MutationResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateOrganization(
        Guid id,
        [FromBody] UpdateAdminOrganizationRequest request,
        CancellationToken cancellationToken)
    {
        var result = await adminOrganizationService.UpdateOrganizationAsync(id, request, cancellationToken);
        return result.ToActionResult(this, "Organization details updated successfully.");
    }

    [HttpPatch("{id:guid}/status")]
    [ProducesResponseType(typeof(MutationResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateStatus(
        Guid id,
        [FromBody] UpdateOrganizationStatusRequest request,
        CancellationToken cancellationToken)
    {
        var result = await adminOrganizationService.UpdateStatusAsync(currentUser, id, request, cancellationToken);
        return result.ToActionResult(this, "Organization verification status updated successfully.");
    }

    [HttpPut("{id:guid}/category")]
    [ProducesResponseType(typeof(MutationResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ChangeCategory(
        Guid id,
        [FromBody] ChangeOrganizationCategoryRequest request,
        CancellationToken cancellationToken)
    {
        var result = await adminOrganizationService.ChangeCategoryAsync(id, request, cancellationToken);
        return result.ToActionResult(this, "Organization category updated successfully.");
    }

    [HttpGet("{id:guid}/members")]
    [ProducesResponseType(typeof(IReadOnlyList<OrganizationMemberDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ListMembers(Guid id, CancellationToken cancellationToken)
    {
        var result = await adminOrganizationService.ListMembersAsync(id, cancellationToken);
        return result.ToActionResult(this);
    }

    [HttpPost("import-hotels")]
    [EnableRateLimiting(RateLimitPolicies.PublicWrite)]
    [RequestSizeLimit(15 * 1024 * 1024)]
    [ProducesResponseType(typeof(HotelImportResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ImportHotelsExcel(
        IFormFile file,
        [FromQuery(Name = "dry_run")] bool dryRun = false,
        [FromQuery(Name = "verify_immediately")] bool verifyImmediately = true,
        CancellationToken cancellationToken = default)
    {
        if (file is null || file.Length == 0)
        {
            return BadRequest(Idtp.Controller.Models.ApiResponse.Fail("Please select a non-empty Excel (.xlsx) file to upload."));
        }

        if (!file.FileName.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(Idtp.Controller.Models.ApiResponse.Fail("Only .xlsx Excel workbooks are supported."));
        }

        await using var stream = file.OpenReadStream();
        var result = await adminHotelImportService.ImportHotelsFromExcelAsync(
            currentUser,
            stream,
            dryRun,
            verifyImmediately,
            cancellationToken);

        var message = dryRun
            ? "Excel workbook analyzed successfully."
            : $"Imported {result.Value?.ImportedCount ?? 0} hotel business account(s) successfully.";

        return result.ToActionResult(this, message);
    }
}
