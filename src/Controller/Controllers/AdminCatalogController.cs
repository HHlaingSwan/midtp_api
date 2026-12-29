using Idtp.Controller.Authentication;
using Idtp.Controller.Extensions;
using Idtp.Controller.Filters;
using Idtp.Entity.Enums;
using Idtp.Service.Common.Interfaces;
using Idtp.Service.Common.Models;
using Idtp.Service.Dtos.Catalog;
using Idtp.Service.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;

namespace Idtp.Controller.Controllers;

[ApiController]
[Idempotent]
[Route("api/v1/admin/catalog")]
public sealed class AdminCatalogController(
    IAdminCatalogService adminCatalogService,
    ICurrentUser currentUser) : ControllerBase
{
    [HttpGet("review-queue")]
    [RequirePermission(PlatformPermissions.CatalogReview)]
    [ProducesResponseType(typeof(IReadOnlyList<CatalogReviewQueueItemDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListReviewQueue(
        [FromQuery(Name = "listing_kind")] string? listingKind,
        CancellationToken cancellationToken)
    {
        var result = await adminCatalogService.ListPendingReviewQueueAsync(listingKind, cancellationToken);
        return result.ToActionResult(this);
    }

    [HttpGet("review-queue/{listingKind}/{listingId:guid}")]
    [RequirePermission(PlatformPermissions.CatalogReview)]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetListingForReview(
        string listingKind,
        Guid listingId,
        CancellationToken cancellationToken)
    {
        var result = await adminCatalogService.GetListingForReviewAsync(listingKind, listingId, cancellationToken);
        return result.ToActionResult(this);
    }

    [HttpPost("review-queue/{listingKind}/{listingId:guid}/decision")]
    [RequirePermission(PlatformPermissions.CatalogReview)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ReviewListing(
        string listingKind,
        Guid listingId,
        [FromBody] CatalogReviewDecisionRequest request,
        CancellationToken cancellationToken)
    {
        var result = await adminCatalogService.ReviewListingAsync(listingKind, listingId, request, cancellationToken);
        return result.ToActionResult(this, "Catalog review decision recorded successfully.");
    }

    [HttpGet("candidates")]
    [RequirePermission(PlatformPermissions.FeaturedManage)]
    [ProducesResponseType(typeof(IReadOnlyList<FeaturedCandidateDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ListFeaturedCandidates(
        [FromQuery(Name = "listing_kind")] string listingKind,
        [FromQuery] string? search,
        CancellationToken cancellationToken)
    {
        var result = await adminCatalogService.ListFeaturedCandidatesAsync(listingKind, search, cancellationToken);
        return result.ToActionResult(this);
    }

    [HttpPut("featured/{listingKind}/{listingId:guid}")]
    [RequirePermission(PlatformPermissions.FeaturedManage)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> SetFeatured(
        string listingKind,
        Guid listingId,
        [FromBody] SetFeaturedListingRequest request,
        CancellationToken cancellationToken)
    {
        var result = await adminCatalogService.SetFeaturedAsync(listingKind, listingId, request, cancellationToken);
        return result.ToActionResult(
            this,
            request.IsFeatured
                ? "Listing added to featured curation."
                : "Listing removed from featured curation.");
    }

    [HttpGet("regional-tips")]
    [RequirePermission(PlatformPermissions.CatalogReview)]
    [ProducesResponseType(typeof(PagedResponse<RegionalTipDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListRegionalTips(
        [FromQuery(Name = "region_id")] Guid? regionId,
        [FromQuery(Name = "tip_type")] string? tipType,
        [FromQuery] string? status,
        [FromQuery] string? search,
        [FromQuery] int? page,
        [FromQuery(Name = "page_size")] int? pageSize,
        CancellationToken cancellationToken)
    {
        var result = await adminCatalogService.ListRegionalTipsAsync(
            regionId,
            tipType,
            status,
            search,
            new PaginationParams(page, pageSize),
            cancellationToken);

        return result.ToActionResult(this);
    }

    [HttpGet("regional-tips/{id:guid}")]
    [RequirePermission(PlatformPermissions.CatalogReview)]
    [ProducesResponseType(typeof(RegionalTipDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetRegionalTip(Guid id, CancellationToken cancellationToken)
    {
        var result = await adminCatalogService.GetRegionalTipAsync(id, cancellationToken);
        return result.ToActionResult(this);
    }

    [HttpPost("regional-tips")]
    [RequirePermission(PlatformPermissions.CatalogReview)]
    [ProducesResponseType(typeof(MutationResultDto), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateRegionalTip(
        [FromBody] WriteRegionalTipRequest request,
        CancellationToken cancellationToken)
    {
        var result = await adminCatalogService.CreateRegionalTipAsync(currentUser.UserId, request, cancellationToken);
        return result.ToCreatedResult(this, created => $"/api/v1/admin/catalog/regional-tips/{created.Id}", "Regional travel tip created successfully.");
    }

    [HttpPut("regional-tips/{id:guid}")]
    [RequirePermission(PlatformPermissions.CatalogReview)]
    [ProducesResponseType(typeof(MutationResultDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateRegionalTip(
        Guid id,
        [FromBody] WriteRegionalTipRequest request,
        CancellationToken cancellationToken)
    {
        var result = await adminCatalogService.UpdateRegionalTipAsync(id, request, cancellationToken);
        return result.ToActionResult(this, "Regional travel tip updated successfully.");
    }
}
