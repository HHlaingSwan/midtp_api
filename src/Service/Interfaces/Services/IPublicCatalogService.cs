using Idtp.Entity.Common;
using Idtp.Service.Common.Models;
using Idtp.Service.Dtos.Catalog;

namespace Idtp.Service.Interfaces.Services;

public interface IPublicCatalogService
{
    Task<Result<IReadOnlyList<PublicCatalogCardDto>>> ListFeaturedAsync(
        string? listingKind,
        string? locale,
        CancellationToken cancellationToken = default);

    Task<Result<PagedResponse<PropertyDto>>> SearchHotelsAsync(
        Guid? regionId,
        string? propertyType,
        int? minStars,
        string? amenity,
        string? search,
        bool? featuredOnly,
        PaginationParams pagination,
        CancellationToken cancellationToken = default);

    Task<Result<PropertyDto>> GetPublishedHotelAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Result<PagedResponse<TourOperatorProfileDto>>> SearchTourOperatorsAsync(
        Guid? regionId,
        string? search,
        bool? featuredOnly,
        PaginationParams pagination,
        CancellationToken cancellationToken = default);

    Task<Result<TourOperatorProfileDto>> GetPublishedTourOperatorAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Result<PagedResponse<TourPackageDto>>> SearchTourPackagesAsync(
        Guid? regionId,
        int? maxDurationDays,
        decimal? maxPrice,
        string? search,
        bool? featuredOnly,
        PaginationParams pagination,
        CancellationToken cancellationToken = default);

    Task<Result<TourPackageDto>> GetPublishedTourPackageAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Result<PagedResponse<GuideProfileDto>>> SearchGuidesAsync(
        Guid? regionId,
        string? language,
        string? search,
        bool? featuredOnly,
        PaginationParams pagination,
        CancellationToken cancellationToken = default);

    Task<Result<GuideProfileDto>> GetPublishedGuideAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Result<PagedResponse<DiningListingDto>>> SearchDiningAsync(Guid? regionId, string? search, PaginationParams pagination, CancellationToken ct = default);
    Task<Result<DiningListingDto>> GetPublishedDiningAsync(Guid id, CancellationToken ct = default);

    Task<Result<PagedResponse<WellnessListingDto>>> SearchWellnessAsync(Guid? regionId, string? search, PaginationParams pagination, CancellationToken ct = default);
    Task<Result<WellnessListingDto>> GetPublishedWellnessAsync(Guid id, CancellationToken ct = default);

    Task<Result<PagedResponse<NightlifeListingDto>>> SearchNightlifeAsync(Guid? regionId, string? search, PaginationParams pagination, CancellationToken ct = default);
    Task<Result<NightlifeListingDto>> GetPublishedNightlifeAsync(Guid id, CancellationToken ct = default);

    Task<Result<PagedResponse<GroundTransportListingDto>>> SearchGroundTransportAsync(Guid? regionId, string? search, PaginationParams pagination, CancellationToken ct = default);
    Task<Result<GroundTransportListingDto>> GetPublishedGroundTransportAsync(Guid id, CancellationToken ct = default);

    Task<Result<PagedResponse<RetailListingDto>>> SearchRetailAsync(Guid? regionId, string? search, PaginationParams pagination, CancellationToken ct = default);
    Task<Result<RetailListingDto>> GetPublishedRetailAsync(Guid id, CancellationToken ct = default);

    Task<Result<PagedResponse<EventOrganizerListingDto>>> SearchEventOrganizersAsync(Guid? regionId, string? search, PaginationParams pagination, CancellationToken ct = default);
    Task<Result<EventOrganizerListingDto>> GetPublishedEventOrganizerAsync(Guid id, CancellationToken ct = default);

    Task<Result<PagedResponse<RegionalTipDto>>> SearchRegionalTipsAsync(
        Guid? regionId,
        string? tipType,
        string? search,
        PaginationParams pagination,
        CancellationToken cancellationToken = default);

    Task<Result<RegionalTipDto>> GetPublishedRegionalTipAsync(Guid id, CancellationToken cancellationToken = default);
}
