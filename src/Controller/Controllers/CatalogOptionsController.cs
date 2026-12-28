using Idtp.Controller.Authentication;
using Idtp.Controller.Extensions;
using Idtp.Controller.Filters;
using Idtp.Entity.Enums;
using Idtp.Service.Common.Interfaces;
using Idtp.Service.Common.Models;
using Idtp.Service.Dtos.Catalog;
using Idtp.Service.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Idtp.Controller.Controllers;

[ApiController]
[Idempotent]
[Route("api/v1/admin/catalog/options")]
[RequirePermission(PlatformPermissions.CatalogReview)]
public sealed class AdminCatalogOptionsController(
    ICatalogOptionService catalogOptionService,
    ICurrentUser currentUser) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<CatalogOptionDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListOptions(
        [FromQuery] string? group,
        [FromQuery(Name = "include_inactive")] bool includeInactive = true,
        CancellationToken cancellationToken = default)
    {
        var result = await catalogOptionService.ListPlatformOptionsAsync(group, includeInactive, cancellationToken);
        return result.ToActionResult(this);
    }

    [HttpPost]
    [ProducesResponseType(typeof(CatalogOptionDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateOption(
        [FromBody] CreateCatalogOptionRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await catalogOptionService.CreatePlatformOptionAsync(currentUser.UserId, request, cancellationToken);
        return result.ToCreatedResult(this, created => $"/api/v1/admin/catalog/options/{created.Id}", "Catalog option created successfully.");
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(MutationResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateOption(
        Guid id,
        [FromBody] UpdateCatalogOptionRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await catalogOptionService.UpdatePlatformOptionAsync(currentUser.UserId, id, request, cancellationToken);
        return result.ToActionResult(this, "Catalog option updated successfully.");
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteOption(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var result = await catalogOptionService.DeletePlatformOptionAsync(currentUser.UserId, id, cancellationToken);
        return result.ToActionResult(this, "Catalog option deleted successfully.");
    }
}

[ApiController]
[Authorize]
[Idempotent]
[Route("api/v1/provider/organizations/{orgId:guid}/catalog-options")]
public sealed class ProviderCatalogOptionsController(
    ICatalogOptionService catalogOptionService,
    ICurrentUser currentUser) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<CatalogOptionDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListForOrganization(
        Guid orgId,
        [FromQuery] string? group,
        CancellationToken cancellationToken = default)
    {
        var result = await catalogOptionService.ListForOrganizationAsync(currentUser.UserId, orgId, group, cancellationToken);
        return result.ToActionResult(this);
    }

    [HttpPost]
    [ProducesResponseType(typeof(CatalogOptionDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateCustomOption(
        Guid orgId,
        [FromBody] CreateProviderCatalogOptionRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await catalogOptionService.CreateProviderOptionAsync(currentUser.UserId, orgId, request, cancellationToken);
        return result.ToCreatedResult(this, created => $"/api/v1/provider/organizations/{orgId}/catalog-options/{created.Id}", "Custom option added successfully.");
    }
}
