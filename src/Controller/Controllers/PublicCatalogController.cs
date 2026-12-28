using Idtp.Controller.Extensions;
using Idtp.Service.Common.Models;
using Idtp.Service.Dtos.Catalog;
using Idtp.Service.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Idtp.Controller.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/v1/catalog")]
public sealed class PublicCatalogController(
    IPublicCatalogService catalogService,
    ICatalogOptionService catalogOptionService) : ControllerBase
{
    [HttpGet("options")]
    [ProducesResponseType(typeof(IReadOnlyList<CatalogOptionDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListOptions(
        [FromQuery] string? group,
        CancellationToken cancellationToken) =>
        (await catalogOptionService.ListPlatformOptionsAsync(group, includeInactive: false, cancellationToken)).ToActionResult(this);
    [HttpGet("featured")]
    [ProducesResponseType(typeof(IReadOnlyList<PublicCatalogCardDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListFeatured(
        [FromQuery(Name = "listing_kind")] string? listingKind,
        [FromQuery] string? locale,
        CancellationToken cancellationToken) =>
        (await catalogService.ListFeaturedAsync(listingKind, locale, cancellationToken)).ToActionResult(this);

    [HttpGet("hotels")]
    [ProducesResponseType(typeof(PagedResponse<PropertyDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> SearchHotels(
        [FromQuery(Name = "region_id")] Guid? regionId,
        [FromQuery(Name = "property_type")] string? propertyType,
        [FromQuery(Name = "min_stars")] int? minStars,
        [FromQuery] string? amenity,
        [FromQuery] string? search,
        [FromQuery(Name = "featured_only")] bool? featuredOnly,
        [FromQuery] int? page,
        [FromQuery(Name = "page_size")] int? pageSize,
        CancellationToken cancellationToken) =>
        (await catalogService.SearchHotelsAsync(
            regionId, propertyType, minStars, amenity, search, featuredOnly,
            new PaginationParams(page, pageSize), cancellationToken)).ToActionResult(this);

    [HttpGet("hotels/{id:guid}")]
    [ProducesResponseType(typeof(PropertyDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetHotel(Guid id, CancellationToken cancellationToken) =>
        (await catalogService.GetPublishedHotelAsync(id, cancellationToken)).ToActionResult(this);

    [HttpGet("tour-operators")]
    [ProducesResponseType(typeof(PagedResponse<TourOperatorProfileDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> SearchTourOperators(
        [FromQuery(Name = "region_id")] Guid? regionId,
        [FromQuery] string? search,
        [FromQuery(Name = "featured_only")] bool? featuredOnly,
        [FromQuery] int? page,
        [FromQuery(Name = "page_size")] int? pageSize,
        CancellationToken cancellationToken) =>
        (await catalogService.SearchTourOperatorsAsync(
            regionId, search, featuredOnly,
            new PaginationParams(page, pageSize), cancellationToken)).ToActionResult(this);

    [HttpGet("tour-operators/{id:guid}")]
    [ProducesResponseType(typeof(TourOperatorProfileDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetTourOperator(Guid id, CancellationToken cancellationToken) =>
        (await catalogService.GetPublishedTourOperatorAsync(id, cancellationToken)).ToActionResult(this);

    [HttpGet("tour-packages")]
    [ProducesResponseType(typeof(PagedResponse<TourPackageDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> SearchTourPackages(
        [FromQuery(Name = "region_id")] Guid? regionId,
        [FromQuery(Name = "max_duration_days")] int? maxDurationDays,
        [FromQuery(Name = "max_price")] decimal? maxPrice,
        [FromQuery] string? search,
        [FromQuery(Name = "featured_only")] bool? featuredOnly,
        [FromQuery] int? page,
        [FromQuery(Name = "page_size")] int? pageSize,
        CancellationToken cancellationToken) =>
        (await catalogService.SearchTourPackagesAsync(
            regionId, maxDurationDays, maxPrice, search, featuredOnly,
            new PaginationParams(page, pageSize), cancellationToken)).ToActionResult(this);

    [HttpGet("tour-packages/{id:guid}")]
    [ProducesResponseType(typeof(TourPackageDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetTourPackage(Guid id, CancellationToken cancellationToken) =>
        (await catalogService.GetPublishedTourPackageAsync(id, cancellationToken)).ToActionResult(this);

    [HttpGet("guides")]
    [ProducesResponseType(typeof(PagedResponse<GuideProfileDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> SearchGuides(
        [FromQuery(Name = "region_id")] Guid? regionId,
        [FromQuery] string? language,
        [FromQuery] string? search,
        [FromQuery(Name = "featured_only")] bool? featuredOnly,
        [FromQuery] int? page,
        [FromQuery(Name = "page_size")] int? pageSize,
        CancellationToken cancellationToken) =>
        (await catalogService.SearchGuidesAsync(
            regionId, language, search, featuredOnly,
            new PaginationParams(page, pageSize), cancellationToken)).ToActionResult(this);

    [HttpGet("guides/{id:guid}")]
    [ProducesResponseType(typeof(GuideProfileDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetGuide(Guid id, CancellationToken cancellationToken) =>
        (await catalogService.GetPublishedGuideAsync(id, cancellationToken)).ToActionResult(this);

    [HttpGet("dining")]
    public async Task<IActionResult> SearchDining([FromQuery(Name = "region_id")] Guid? regionId, [FromQuery] string? search, [FromQuery] int? page, [FromQuery(Name = "page_size")] int? pageSize, CancellationToken ct) =>
        (await catalogService.SearchDiningAsync(regionId, search, new PaginationParams(page, pageSize), ct)).ToActionResult(this);

    [HttpGet("dining/{id:guid}")]
    public async Task<IActionResult> GetDining(Guid id, CancellationToken ct) =>
        (await catalogService.GetPublishedDiningAsync(id, ct)).ToActionResult(this);

    [HttpGet("wellness")]
    public async Task<IActionResult> SearchWellness([FromQuery(Name = "region_id")] Guid? regionId, [FromQuery] string? search, [FromQuery] int? page, [FromQuery(Name = "page_size")] int? pageSize, CancellationToken ct) =>
        (await catalogService.SearchWellnessAsync(regionId, search, new PaginationParams(page, pageSize), ct)).ToActionResult(this);

    [HttpGet("wellness/{id:guid}")]
    public async Task<IActionResult> GetWellness(Guid id, CancellationToken ct) =>
        (await catalogService.GetPublishedWellnessAsync(id, ct)).ToActionResult(this);

    [HttpGet("nightlife")]
    public async Task<IActionResult> SearchNightlife([FromQuery(Name = "region_id")] Guid? regionId, [FromQuery] string? search, [FromQuery] int? page, [FromQuery(Name = "page_size")] int? pageSize, CancellationToken ct) =>
        (await catalogService.SearchNightlifeAsync(regionId, search, new PaginationParams(page, pageSize), ct)).ToActionResult(this);

    [HttpGet("nightlife/{id:guid}")]
    public async Task<IActionResult> GetNightlife(Guid id, CancellationToken ct) =>
        (await catalogService.GetPublishedNightlifeAsync(id, ct)).ToActionResult(this);

    [HttpGet("ground-transport")]
    public async Task<IActionResult> SearchGroundTransport([FromQuery(Name = "region_id")] Guid? regionId, [FromQuery] string? search, [FromQuery] int? page, [FromQuery(Name = "page_size")] int? pageSize, CancellationToken ct) =>
        (await catalogService.SearchGroundTransportAsync(regionId, search, new PaginationParams(page, pageSize), ct)).ToActionResult(this);

    [HttpGet("ground-transport/{id:guid}")]
    public async Task<IActionResult> GetGroundTransport(Guid id, CancellationToken ct) =>
        (await catalogService.GetPublishedGroundTransportAsync(id, ct)).ToActionResult(this);

    [HttpGet("retail")]
    public async Task<IActionResult> SearchRetail([FromQuery(Name = "region_id")] Guid? regionId, [FromQuery] string? search, [FromQuery] int? page, [FromQuery(Name = "page_size")] int? pageSize, CancellationToken ct) =>
        (await catalogService.SearchRetailAsync(regionId, search, new PaginationParams(page, pageSize), ct)).ToActionResult(this);

    [HttpGet("retail/{id:guid}")]
    public async Task<IActionResult> GetRetail(Guid id, CancellationToken ct) =>
        (await catalogService.GetPublishedRetailAsync(id, ct)).ToActionResult(this);

    [HttpGet("event-organizers")]
    public async Task<IActionResult> SearchEventOrganizers([FromQuery(Name = "region_id")] Guid? regionId, [FromQuery] string? search, [FromQuery] int? page, [FromQuery(Name = "page_size")] int? pageSize, CancellationToken ct) =>
        (await catalogService.SearchEventOrganizersAsync(regionId, search, new PaginationParams(page, pageSize), ct)).ToActionResult(this);

    [HttpGet("event-organizers/{id:guid}")]
    public async Task<IActionResult> GetEventOrganizer(Guid id, CancellationToken ct) =>
        (await catalogService.GetPublishedEventOrganizerAsync(id, ct)).ToActionResult(this);

    [HttpGet("regional-tips")]
    [ProducesResponseType(typeof(PagedResponse<RegionalTipDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> SearchRegionalTips(
        [FromQuery(Name = "region_id")] Guid? regionId,
        [FromQuery(Name = "tip_type")] string? tipType,
        [FromQuery] string? search,
        [FromQuery] int? page,
        [FromQuery(Name = "page_size")] int? pageSize,
        CancellationToken cancellationToken) =>
        (await catalogService.SearchRegionalTipsAsync(
            regionId, tipType, search,
            new PaginationParams(page, pageSize), cancellationToken)).ToActionResult(this);

    [HttpGet("regional-tips/{id:guid}")]
    [ProducesResponseType(typeof(RegionalTipDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetRegionalTip(Guid id, CancellationToken cancellationToken) =>
        (await catalogService.GetPublishedRegionalTipAsync(id, cancellationToken)).ToActionResult(this);
}
