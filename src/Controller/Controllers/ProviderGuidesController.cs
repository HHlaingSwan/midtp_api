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
[Route("api/v1/provider/organizations/{organizationId:guid}/guides")]
public sealed class ProviderGuidesController(
    IProviderGuideService guideService,
    ICurrentUser currentUser) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<GuideProfileDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListGuides(Guid organizationId, CancellationToken cancellationToken)
    {
        var result = await guideService.ListGuidesAsync(currentUser.UserId, organizationId, cancellationToken);
        return result.ToActionResult(this);
    }

    [HttpGet("{guideId:guid}")]
    [ProducesResponseType(typeof(GuideProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetGuide(
        Guid organizationId,
        Guid guideId,
        CancellationToken cancellationToken)
    {
        var result = await guideService.GetGuideAsync(currentUser.UserId, organizationId, guideId, cancellationToken);
        return result.ToActionResult(this);
    }

    [HttpPost]
    [ProducesResponseType(typeof(GuideProfileDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateGuide(
        Guid organizationId,
        [FromBody] WriteGuideProfileRequest request,
        CancellationToken cancellationToken)
    {
        var result = await guideService.CreateGuideAsync(currentUser.UserId, organizationId, request, cancellationToken);
        return result.ToCreatedResult(this, created => $"/api/v1/provider/organizations/{organizationId}/guides/{created.Id}", "Tour guide profile created successfully.");
    }

    [HttpPut("{guideId:guid}")]
    [ProducesResponseType(typeof(GuideProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateGuide(
        Guid organizationId,
        Guid guideId,
        [FromBody] WriteGuideProfileRequest request,
        CancellationToken cancellationToken)
    {
        var result = await guideService.UpdateGuideAsync(currentUser.UserId, organizationId, guideId, request, cancellationToken);
        return result.ToActionResult(this, "Tour guide profile updated successfully.");
    }

    [HttpPost("{guideId:guid}/submit")]
    [ProducesResponseType(typeof(GuideProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> SubmitGuide(
        Guid organizationId,
        Guid guideId,
        CancellationToken cancellationToken)
    {
        var result = await guideService.SubmitGuideAsync(currentUser.UserId, organizationId, guideId, cancellationToken);
        return result.ToActionResult(this, "Tour guide profile submitted to the Ministry review queue.");
    }

    [HttpPost("{guideId:guid}/withdraw")]
    [ProducesResponseType(typeof(GuideProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> WithdrawGuide(
        Guid organizationId,
        Guid guideId,
        CancellationToken cancellationToken)
    {
        var result = await guideService.WithdrawGuideAsync(currentUser.UserId, organizationId, guideId, cancellationToken);
        return result.ToActionResult(this, "Tour guide profile returned to Draft.");
    }
}
