using Idtp.Controller.Extensions;
using Idtp.Controller.Filters;
using Idtp.Service.Common.Interfaces;
using Idtp.Service.Dtos.Catalog;
using Idtp.Service.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Idtp.Controller.Controllers;

[ApiController]
[Authorize]
[Idempotent]
[Route("api/v1/provider/organizations/{organizationId:guid}")]
public sealed class ProviderToursController(
    IProviderTourService tourService,
    ICurrentUser currentUser) : ControllerBase
{
    [HttpGet("operator-profile")]
    [ProducesResponseType(typeof(TourOperatorProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetOperatorProfile(Guid organizationId, CancellationToken cancellationToken)
    {
        var result = await tourService.GetOperatorProfileAsync(currentUser.UserId, organizationId, cancellationToken);
        return result.ToActionResult(this);
    }

    [HttpPut("operator-profile")]
    [ProducesResponseType(typeof(TourOperatorProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UpsertOperatorProfile(
        Guid organizationId,
        [FromBody] WriteTourOperatorProfileRequest request,
        CancellationToken cancellationToken)
    {
        var result = await tourService.UpsertOperatorProfileAsync(currentUser.UserId, organizationId, request, cancellationToken);
        return result.ToActionResult(this, "Tour operator profile saved successfully.");
    }

    [HttpPost("operator-profile/submit")]
    [ProducesResponseType(typeof(TourOperatorProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> SubmitOperatorProfile(Guid organizationId, CancellationToken cancellationToken)
    {
        var result = await tourService.SubmitOperatorProfileAsync(currentUser.UserId, organizationId, cancellationToken);
        return result.ToActionResult(this, "Tour operator profile submitted to the Ministry review queue.");
    }

    [HttpPost("operator-profile/withdraw")]
    [ProducesResponseType(typeof(TourOperatorProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> WithdrawOperatorProfile(Guid organizationId, CancellationToken cancellationToken)
    {
        var result = await tourService.WithdrawOperatorProfileAsync(currentUser.UserId, organizationId, cancellationToken);
        return result.ToActionResult(this, "Tour operator profile returned to Draft.");
    }

    [HttpGet("tour-packages")]
    [ProducesResponseType(typeof(IReadOnlyList<TourPackageDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListPackages(Guid organizationId, CancellationToken cancellationToken)
    {
        var result = await tourService.ListPackagesAsync(currentUser.UserId, organizationId, cancellationToken);
        return result.ToActionResult(this);
    }

    [HttpGet("tour-packages/{packageId:guid}")]
    [ProducesResponseType(typeof(TourPackageDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPackage(
        Guid organizationId,
        Guid packageId,
        CancellationToken cancellationToken)
    {
        var result = await tourService.GetPackageAsync(currentUser.UserId, organizationId, packageId, cancellationToken);
        return result.ToActionResult(this);
    }

    [HttpPost("tour-packages")]
    [ProducesResponseType(typeof(TourPackageDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreatePackage(
        Guid organizationId,
        [FromBody] WriteTourPackageRequest request,
        CancellationToken cancellationToken)
    {
        var result = await tourService.CreatePackageAsync(currentUser.UserId, organizationId, request, cancellationToken);
        return result.ToCreatedResult(this, created => $"/api/v1/provider/organizations/{organizationId}/tour-packages/{created.Id}", "Tour package created successfully.");
    }

    [HttpPut("tour-packages/{packageId:guid}")]
    [ProducesResponseType(typeof(TourPackageDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdatePackage(
        Guid organizationId,
        Guid packageId,
        [FromBody] WriteTourPackageRequest request,
        CancellationToken cancellationToken)
    {
        var result = await tourService.UpdatePackageAsync(currentUser.UserId, organizationId, packageId, request, cancellationToken);
        return result.ToActionResult(this, "Tour package updated successfully.");
    }

    [HttpPost("tour-packages/{packageId:guid}/submit")]
    [ProducesResponseType(typeof(TourPackageDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> SubmitPackage(
        Guid organizationId,
        Guid packageId,
        CancellationToken cancellationToken)
    {
        var result = await tourService.SubmitPackageAsync(currentUser.UserId, organizationId, packageId, cancellationToken);
        return result.ToActionResult(this, "Tour package published successfully.");
    }

    [HttpPost("tour-packages/{packageId:guid}/publish")]
    [ProducesResponseType(typeof(TourPackageDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> PublishPackage(
        Guid organizationId,
        Guid packageId,
        CancellationToken cancellationToken)
    {
        var result = await tourService.PublishPackageAsync(currentUser.UserId, organizationId, packageId, cancellationToken);
        return result.ToActionResult(this, "Tour package published successfully.");
    }

    [HttpPost("tour-packages/{packageId:guid}/withdraw")]
    [ProducesResponseType(typeof(TourPackageDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> WithdrawPackage(
        Guid organizationId,
        Guid packageId,
        CancellationToken cancellationToken)
    {
        var result = await tourService.WithdrawPackageAsync(currentUser.UserId, organizationId, packageId, cancellationToken);
        return result.ToActionResult(this, "Tour package returned to Draft.");
    }

    [HttpDelete("tour-packages/{packageId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeletePackage(
        Guid organizationId,
        Guid packageId,
        CancellationToken cancellationToken)
    {
        var result = await tourService.DeletePackageAsync(currentUser.UserId, organizationId, packageId, cancellationToken);
        return result.ToActionResult(this, "Tour package deleted successfully.");
    }
}
