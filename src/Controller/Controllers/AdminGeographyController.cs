using Idtp.Controller.Authentication;
using Idtp.Controller.Extensions;
using Idtp.Controller.Filters;
using Idtp.Entity.Enums;
using Idtp.Service.Common.Models;
using Idtp.Service.Dtos.Geography;
using Idtp.Service.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;

namespace Idtp.Controller.Controllers;

[ApiController]
[Idempotent]
[Route("api/v1/admin/geography")]
[RequirePermission(PlatformPermissions.GeographyManage)]
public sealed class AdminGeographyController(IAdminGeographyService adminGeographyService) : ControllerBase
{
    [HttpGet("regions")]
    [ProducesResponseType(typeof(PagedResponse<AdminRegionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ListRegions(
        [FromQuery] string? level,
        [FromQuery(Name = "country_id")] Guid? countryId,
        [FromQuery(Name = "parent_id")] Guid? parentId,
        [FromQuery(Name = "is_active")] bool? isActive,
        [FromQuery] string? search,
        [FromQuery] int? page,
        [FromQuery(Name = "page_size")] int? pageSize,
        CancellationToken cancellationToken)
    {
        var result = await adminGeographyService.ListRegionsAsync(
            level,
            countryId,
            parentId,
            isActive,
            search,
            new PaginationParams(page, pageSize),
            cancellationToken);

        return result.ToActionResult(this);
    }

    [HttpGet("regions/{id:guid}")]
    [ProducesResponseType(typeof(AdminRegionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetRegionById(Guid id, CancellationToken cancellationToken)
    {
        var result = await adminGeographyService.GetRegionByIdAsync(id, cancellationToken);
        return result.ToActionResult(this);
    }

    [HttpPost("regions")]
    [ProducesResponseType(typeof(MutationResultDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateRegion(
        [FromBody] CreateRegionRequest request,
        CancellationToken cancellationToken)
    {
        var result = await adminGeographyService.CreateRegionAsync(request, cancellationToken);
        return result.ToCreatedResult(this, created => $"/api/v1/admin/geography/regions/{created.Id}", "Geographic area created successfully.");
    }

    [HttpPut("regions/{id:guid}")]
    [ProducesResponseType(typeof(MutationResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateRegion(
        Guid id,
        [FromBody] UpdateRegionRequest request,
        CancellationToken cancellationToken)
    {
        var result = await adminGeographyService.UpdateRegionAsync(id, request, cancellationToken);
        return result.ToActionResult(this, "Geographic area updated successfully.");
    }
}
