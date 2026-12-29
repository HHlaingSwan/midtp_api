using Idtp.Entity.Common;
using Idtp.Service.Common.Models;
using Idtp.Service.Dtos.Catalog;

namespace Idtp.Service.Interfaces.Services;

public interface IAdminCatalogService
{
    Task<Result<IReadOnlyList<CatalogReviewQueueItemDto>>> ListPendingReviewQueueAsync(
        string? listingKind,
        CancellationToken cancellationToken = default);

    Task<Result<PropertyDto>> GetHotelForReviewAsync(
        Guid listingId,
        CancellationToken cancellationToken = default);

    Task<Result<object>> GetListingForReviewAsync(
        string listingKind,
        Guid listingId,
        CancellationToken cancellationToken = default);

    Task<Result> ReviewListingAsync(
        string listingKind,
        Guid listingId,
        CatalogReviewDecisionRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<IReadOnlyList<FeaturedCandidateDto>>> ListFeaturedCandidatesAsync(
        string listingKind,
        string? search,
        CancellationToken cancellationToken = default);

    Task<Result> SetFeaturedAsync(
        string listingKind,
        Guid listingId,
        SetFeaturedListingRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<PagedResponse<RegionalTipDto>>> ListRegionalTipsAsync(
        Guid? regionId,
        string? tipType,
        string? status,
        string? search,
        PaginationParams pagination,
        CancellationToken cancellationToken = default);

    Task<Result<RegionalTipDto>> GetRegionalTipAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<Result<MutationResultDto>> CreateRegionalTipAsync(
        Guid authorUserId,
        WriteRegionalTipRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<MutationResultDto>> UpdateRegionalTipAsync(
        Guid id,
        WriteRegionalTipRequest request,
        CancellationToken cancellationToken = default);
}
