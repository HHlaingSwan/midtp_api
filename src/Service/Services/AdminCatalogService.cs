using Idtp.Entity.Common;
using Idtp.Entity.Entities;
using Idtp.Entity.Enums;
using Idtp.Service.Common.Interfaces;
using Idtp.Service.Common.Models;
using Idtp.Service.Dtos;
using Idtp.Service.Dtos.Catalog;
using Idtp.Service.Interfaces.Repositories;
using Idtp.Service.Interfaces.Services;

namespace Idtp.Service.Services;

public sealed class AdminCatalogService(
    IHotelRepository hotelRepository,
    ITourRepository tourRepository,
    IGuideRepository guideRepository,
    IDiningRepository diningRepository,
    IWellnessRepository wellnessRepository,
    INightlifeRepository nightlifeRepository,
    IGroundTransportRepository groundTransportRepository,
    IRetailRepository retailRepository,
    IEventOrganizerRepository eventOrganizerRepository,
    IRegionalTipRepository regionalTipRepository,
    IAuditService auditService,
    ICacheService cacheService,
    ICurrentUser currentUser,
    IUnitOfWork unitOfWork,
    IClock clock) : IAdminCatalogService
{
    public async Task<Result<IReadOnlyList<CatalogReviewQueueItemDto>>> ListPendingReviewQueueAsync(
        string? listingKind,
        CancellationToken cancellationToken = default)
    {
        var queue = new List<CatalogReviewQueueItemDto>();

        bool Wants(string kind) =>
            string.IsNullOrWhiteSpace(listingKind) ||
            string.Equals(listingKind, kind, StringComparison.OrdinalIgnoreCase);

        if (Wants("Hotel"))
        {
            queue.AddRange((await hotelRepository.ListPendingReviewAsync(cancellationToken)).Select(x => ToQueueItem("Hotel", x)));
        }
        if (Wants("TourOperator"))
        {
            queue.AddRange((await tourRepository.ListPendingOperatorsAsync(cancellationToken)).Select(x => ToQueueItem("TourOperator", x)));
        }
        if (Wants("TourGuide"))
        {
            queue.AddRange((await guideRepository.ListPendingReviewAsync(cancellationToken)).Select(x => ToQueueItem("TourGuide", x)));
        }
        if (Wants("Dining"))
        {
            queue.AddRange((await diningRepository.ListPendingReviewAsync(cancellationToken)).Select(x => ToQueueItem("Dining", x)));
        }
        if (Wants("Wellness"))
        {
            queue.AddRange((await wellnessRepository.ListPendingReviewAsync(cancellationToken)).Select(x => ToQueueItem("Wellness", x)));
        }
        if (Wants("Nightlife"))
        {
            queue.AddRange((await nightlifeRepository.ListPendingReviewAsync(cancellationToken)).Select(x => ToQueueItem("Nightlife", x)));
        }
        if (Wants("GroundTransport"))
        {
            queue.AddRange((await groundTransportRepository.ListPendingReviewAsync(cancellationToken)).Select(x => ToQueueItem("GroundTransport", x)));
        }
        if (Wants("Retail"))
        {
            queue.AddRange((await retailRepository.ListPendingReviewAsync(cancellationToken)).Select(x => ToQueueItem("Retail", x)));
        }
        if (Wants("EventOrganizer"))
        {
            queue.AddRange((await eventOrganizerRepository.ListPendingReviewAsync(cancellationToken)).Select(x => ToQueueItem("EventOrganizer", x)));
        }

        var ordered = queue
            .Where(q => currentUser.CanAccessRegion(q.RegionId) && currentUser.CanAccessCategory(q.ListingKind))
            .OrderBy(q => q.SubmittedAt)
            .ToArray();
        return Result<IReadOnlyList<CatalogReviewQueueItemDto>>.Success(ordered);
    }

    public async Task<Result<PropertyDto>> GetHotelForReviewAsync(
        Guid listingId,
        CancellationToken cancellationToken = default)
    {
        if (!currentUser.CanAccessCategory("Hotel"))
        {
            return Result<PropertyDto>.Failure(
                AppError.Forbidden(
                    "category_access_denied",
                    "You do not have permission to view or review Hotel listings."));
        }

        var property = await hotelRepository.GetPropertyByIdAsync(listingId, includeRooms: true, cancellationToken);
        if (property is null)
        {
            return Result<PropertyDto>.Failure(
                AppError.NotFound("hotel_not_found", "Hotel property was not found."));
        }

        if (!currentUser.CanAccessRegion(property.RegionId))
        {
            return Result<PropertyDto>.Failure(
                AppError.Forbidden(
                    "region_access_denied",
                    "You do not have permission to view or review listings in this region."));
        }

        return Result<PropertyDto>.Success(property.ToDto());
    }

    public async Task<Result<object>> GetListingForReviewAsync(
        string listingKind,
        Guid listingId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(listingKind))
        {
            return Result<object>.Failure(
                AppError.Validation("missing_listing_kind", "listing_kind is required."));
        }

        if (!currentUser.CanAccessCategory(listingKind))
        {
            return CategoryForbidden();
        }

        switch (listingKind.Trim().ToLowerInvariant())
        {
            case "hotel" or "accommodation" or "property":
            {
                var p = await hotelRepository.GetPropertyByIdAsync(listingId, includeRooms: true, cancellationToken);
                if (p is null) return Result<object>.Failure(AppError.NotFound("hotel_not_found", "Hotel property was not found."));
                if (!currentUser.CanAccessRegion(p.RegionId)) return RegionForbidden();
                return Result<object>.Success(p.ToDto());
            }
            case "touroperator" or "tour-operator":
            {
                var op = await tourRepository.GetOperatorProfileByIdAsync(listingId, cancellationToken);
                if (op is null) return Result<object>.Failure(AppError.NotFound("tour_operator_not_found", "Tour operator profile was not found."));
                if (!currentUser.CanAccessRegion(op.RegionId)) return RegionForbidden();
                return Result<object>.Success(op.ToDto());
            }
            case "tourpackage" or "tour-package" or "package":
            {
                var pkg = await tourRepository.GetPackageByIdAsync(listingId, cancellationToken);
                if (pkg is null) return Result<object>.Failure(AppError.NotFound("tour_package_not_found", "Tour package was not found."));
                if (!currentUser.CanAccessRegion(pkg.RegionId)) return RegionForbidden();
                return Result<object>.Success(pkg.ToDto());
            }
            case "tourguide" or "tour-guide" or "guide":
            {
                var guide = await guideRepository.GetByIdAsync(listingId, cancellationToken);
                if (guide is null) return Result<object>.Failure(AppError.NotFound("guide_not_found", "Guide profile was not found."));
                if (!currentUser.CanAccessRegion(guide.RegionId)) return RegionForbidden();
                return Result<object>.Success(guide.ToDto());
            }
            case "dining":
            {
                var item = await diningRepository.GetByIdAsync(listingId, cancellationToken);
                if (item is null) return Result<object>.Failure(AppError.NotFound("dining_not_found", "Dining listing was not found."));
                if (!currentUser.CanAccessRegion(item.RegionId)) return RegionForbidden();
                return Result<object>.Success(item.ToDto());
            }
            case "wellness":
            {
                var item = await wellnessRepository.GetByIdAsync(listingId, cancellationToken);
                if (item is null) return Result<object>.Failure(AppError.NotFound("wellness_not_found", "Wellness listing was not found."));
                if (!currentUser.CanAccessRegion(item.RegionId)) return RegionForbidden();
                return Result<object>.Success(item.ToDto());
            }
            case "nightlife":
            {
                var item = await nightlifeRepository.GetByIdAsync(listingId, cancellationToken);
                if (item is null) return Result<object>.Failure(AppError.NotFound("nightlife_not_found", "Nightlife listing was not found."));
                if (!currentUser.CanAccessRegion(item.RegionId)) return RegionForbidden();
                return Result<object>.Success(item.ToDto());
            }
            case "groundtransport" or "ground-transport":
            {
                var item = await groundTransportRepository.GetByIdAsync(listingId, cancellationToken);
                if (item is null) return Result<object>.Failure(AppError.NotFound("transport_not_found", "Ground transport listing was not found."));
                if (!currentUser.CanAccessRegion(item.RegionId)) return RegionForbidden();
                return Result<object>.Success(item.ToDto());
            }
            case "retail":
            {
                var item = await retailRepository.GetByIdAsync(listingId, cancellationToken);
                if (item is null) return Result<object>.Failure(AppError.NotFound("retail_not_found", "Retail listing was not found."));
                if (!currentUser.CanAccessRegion(item.RegionId)) return RegionForbidden();
                return Result<object>.Success(item.ToDto());
            }
            case "eventorganizer" or "event-organizer":
            {
                var item = await eventOrganizerRepository.GetByIdAsync(listingId, cancellationToken);
                if (item is null) return Result<object>.Failure(AppError.NotFound("event_organizer_not_found", "Event organizer listing was not found."));
                if (!currentUser.CanAccessRegion(item.RegionId)) return RegionForbidden();
                return Result<object>.Success(item.ToDto());
            }
            default:
                return Result<object>.Failure(
                    AppError.Validation("unknown_listing_kind", $"Unsupported listing kind '{listingKind}'."));
        }
    }

    private static Result<object> RegionForbidden() =>
        Result<object>.Failure(
            AppError.Forbidden(
                "region_access_denied",
                "You do not have permission to view or review listings in this region."));

    private static Result<object> CategoryForbidden() =>
        Result<object>.Failure(
            AppError.Forbidden(
                "category_access_denied",
                "You do not have permission to view or review listings in this category."));

    public async Task<Result> ReviewListingAsync(
        string listingKind,
        Guid listingId,
        CatalogReviewDecisionRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!Enum.TryParse<ListingStatus>(request.Status, ignoreCase: true, out var decisionStatus))
        {
            return Result.Failure(
                AppError.Validation("invalid_decision_status", "Status must be Published, ReturnedForChanges, Suspended, or Archived."));
        }

        if (decisionStatus == ListingStatus.Published && !currentUser.HasPermission(PlatformPermissions.CatalogPublish))
        {
            return Result.Failure(
                AppError.Forbidden(
                    "publish_permission_required",
                    "You do not have permission to publish listings. You can review or return this listing, or ask an administrator to grant the Publish Catalog permission."));
        }

        if (!currentUser.CanAccessCategory(listingKind))
        {
            return Result.Failure(
                AppError.Forbidden(
                    "category_access_denied",
                    "You cannot review or update listings outside your assigned category scope."));
        }

        var resolved = await FindListingWithUpdaterAsync(listingKind, listingId, cancellationToken);
        if (resolved is null)
        {
            return Result.Failure(AppError.NotFound("listing_not_found", $"Listing '{listingId}' of kind '{listingKind}' was not found."));
        }

        var (listing, markUpdated) = resolved.Value;
        if (!currentUser.CanAccessRegion(listing.RegionId))
        {
            return Result.Failure(
                AppError.Forbidden(
                    "region_access_denied",
                    "You cannot review or update listings outside your assigned region(s)."));
        }

        if (ConcurrencyGuard.Check(listing, request.ExpectedVersion) is { } conflict)
        {
            return Result.Failure(conflict);
        }

        var transition = CatalogWorkflow.ApplyAdminDecision(listing, decisionStatus, request.ReviewNote, clock.UtcNow);
        if (transition.IsFailure)
        {
            return transition;
        }

        markUpdated();
        auditService.Record(currentUser.UserId, "catalog.reviewed", listingKind, listingId.ToString("D"), details: new { Status = decisionStatus.ToString() });
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await cacheService.BumpNamespaceVersionAsync(CacheNamespaces.Catalog, cancellationToken);
        return Result.Success();
    }

    public async Task<Result<IReadOnlyList<FeaturedCandidateDto>>> ListFeaturedCandidatesAsync(
        string listingKind,
        string? search,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(listingKind))
        {
            return Result<IReadOnlyList<FeaturedCandidateDto>>.Failure(
                AppError.Validation("missing_listing_kind", "listing_kind is required."));
        }

        var cleanSearch = search?.Trim();
        IReadOnlyList<ICatalogListing> items;
        string canonicalKind;

        switch (listingKind.Trim().ToLowerInvariant())
        {
            case "hotel" or "accommodation" or "property":
                canonicalKind = "Hotel";
                items = (await hotelRepository.SearchPublishedAsync(null, null, null, null, cleanSearch, null, 0, 100, cancellationToken)).Items;
                break;
            case "tourpackage" or "package":
                canonicalKind = "TourPackage";
                items = (await tourRepository.SearchPublishedPackagesAsync(null, null, null, cleanSearch, null, 0, 100, cancellationToken)).Items;
                break;
            case "tourguide" or "guide":
                canonicalKind = "TourGuide";
                items = (await guideRepository.SearchPublishedAsync(null, null, cleanSearch, null, 0, 100, cancellationToken)).Items;
                break;
            case "dining" or "restaurant":
                canonicalKind = "Dining";
                items = (await diningRepository.SearchPublishedAsync(null, cleanSearch, null, 0, 100, cancellationToken)).Items;
                break;
            case "wellness":
                canonicalKind = "Wellness";
                items = (await wellnessRepository.SearchPublishedAsync(null, cleanSearch, null, 0, 100, cancellationToken)).Items;
                break;
            case "nightlife":
                canonicalKind = "Nightlife";
                items = (await nightlifeRepository.SearchPublishedAsync(null, cleanSearch, null, 0, 100, cancellationToken)).Items;
                break;
            case "groundtransport" or "transport":
                canonicalKind = "GroundTransport";
                items = (await groundTransportRepository.SearchPublishedAsync(null, cleanSearch, null, 0, 100, cancellationToken)).Items;
                break;
            case "retail" or "souvenir":
                canonicalKind = "Retail";
                items = (await retailRepository.SearchPublishedAsync(null, cleanSearch, null, 0, 100, cancellationToken)).Items;
                break;
            case "eventorganizer" or "event":
                canonicalKind = "EventOrganizer";
                items = (await eventOrganizerRepository.SearchPublishedAsync(null, cleanSearch, null, 0, 100, cancellationToken)).Items;
                break;
            default:
                return Result<IReadOnlyList<FeaturedCandidateDto>>.Failure(
                    AppError.Validation("invalid_listing_kind", $"Unknown listing kind '{listingKind}'."));
        }

        var dtos = items
            .Select(x => new FeaturedCandidateDto(
                x.Id,
                canonicalKind,
                x.NameEn,
                x.NameMy,
                x.IsFeatured,
                x.FeaturedOrder,
                x.Version))
            .ToArray();

        return Result<IReadOnlyList<FeaturedCandidateDto>>.Success(dtos);
    }

    public async Task<Result> SetFeaturedAsync(
        string listingKind,
        Guid listingId,
        SetFeaturedListingRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.IsFeatured && request.FeaturedOrder is < 1 or > 100)
        {
            return Result.Failure(
                AppError.Validation("invalid_featured_order", "featured_order must be between 1 and 100 when is_featured is true."));
        }

        var resolved = await FindListingWithUpdaterAsync(listingKind, listingId, cancellationToken);
        if (resolved is null)
        {
            return Result.Failure(AppError.NotFound("listing_not_found", $"Listing '{listingId}' of kind '{listingKind}' was not found."));
        }

        var (listing, markUpdated) = resolved.Value;
        if (ConcurrencyGuard.Check(listing, request.ExpectedVersion) is { } conflict)
        {
            return Result.Failure(conflict);
        }

        if (request.IsFeatured && listing.Status != ListingStatus.Published)
        {
            return Result.Failure(AppError.Conflict("listing_not_published", "Only Published listings can be marked featured."));
        }

        listing.IsFeatured = request.IsFeatured;
        listing.FeaturedOrder = request.IsFeatured ? (request.FeaturedOrder ?? 50) : null;

        markUpdated();
        auditService.Record(currentUser.UserId, "catalog.featured_updated", listingKind, listingId.ToString("D"), details: new { request.IsFeatured, listing.FeaturedOrder });
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await cacheService.BumpNamespaceVersionAsync(CacheNamespaces.Catalog, cancellationToken);
        return Result.Success();
    }

    public async Task<Result<PagedResponse<RegionalTipDto>>> ListRegionalTipsAsync(
        Guid? regionId,
        string? tipType,
        string? status,
        string? search,
        PaginationParams pagination,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pagination);

        RegionalTipType? parsedType = null;
        if (!string.IsNullOrWhiteSpace(tipType))
        {
            if (!Enum.TryParse<RegionalTipType>(tipType, true, out var tt))
            {
                return Result<PagedResponse<RegionalTipDto>>.Failure(AppError.Validation("invalid_tip_type", "Unknown regional tip type."));
            }
            parsedType = tt;
        }

        ListingStatus? parsedStatus = null;
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Enum.TryParse<ListingStatus>(status, true, out var st))
            {
                return Result<PagedResponse<RegionalTipDto>>.Failure(AppError.Validation("invalid_status", "Unknown tip status."));
            }
            parsedStatus = st;
        }

        var (items, totalCount) = await regionalTipRepository.ListAsync(
            regionId,
            parsedType,
            parsedStatus,
            search?.Trim(),
            pagination.Offset,
            pagination.PageSize,
            cancellationToken);

        return Result<PagedResponse<RegionalTipDto>>.Success(
            new PagedResponse<RegionalTipDto>(items.Select(t => t.ToDto()).ToArray(), totalCount, pagination.Page, pagination.PageSize));
    }

    public async Task<Result<RegionalTipDto>> GetRegionalTipAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var tip = await regionalTipRepository.GetByIdAsync(id, cancellationToken);
        return tip is null
            ? Result<RegionalTipDto>.Failure(AppError.NotFound("regional_tip_not_found", "Regional tip was not found."))
            : Result<RegionalTipDto>.Success(tip.ToDto());
    }

    public async Task<Result<MutationResultDto>> CreateRegionalTipAsync(
        Guid authorUserId,
        WriteRegionalTipRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var validation = ValidateTipRequest(request, out var tipType, out var status);
        if (validation.IsFailure)
        {
            return Result<MutationResultDto>.Failure(validation.Error!.Value);
        }

        var now = clock.UtcNow;
        var tip = new RegionalTip
        {
            Id = Guid.NewGuid(),
            RegionId = request.RegionId,
            AuthorUserId = authorUserId,
            Status = status,
            TipType = tipType,
            TitleEn = request.TitleEn.Trim(),
            TitleMy = request.TitleMy.Trim(),
            ContentEn = request.ContentEn.Trim(),
            ContentMy = request.ContentMy.Trim(),
            CoverMediaId = request.CoverMediaId,
            GalleryMediaIds = CatalogWorkflow.CleanGuids(request.GalleryMediaIds),
            PublishedAt = status == ListingStatus.Published ? now : null,
            CreatedAt = now
        };

        regionalTipRepository.Add(tip);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<MutationResultDto>.Success(new MutationResultDto(tip.Id, tip.Status.ToString(), tip.Version));
    }

    public async Task<Result<MutationResultDto>> UpdateRegionalTipAsync(
        Guid id,
        WriteRegionalTipRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var validation = ValidateTipRequest(request, out var tipType, out var status);
        if (validation.IsFailure)
        {
            return Result<MutationResultDto>.Failure(validation.Error!.Value);
        }

        var tip = await regionalTipRepository.GetByIdAsync(id, cancellationToken);
        if (tip is null)
        {
            return Result<MutationResultDto>.Failure(AppError.NotFound("regional_tip_not_found", "Regional tip was not found."));
        }

        if (ConcurrencyGuard.Check(tip, request.ExpectedVersion) is { } conflict)
        {
            return Result<MutationResultDto>.Failure(conflict);
        }

        tip.RegionId = request.RegionId;
        tip.TipType = tipType;
        tip.TitleEn = request.TitleEn.Trim();
        tip.TitleMy = request.TitleMy.Trim();
        tip.ContentEn = request.ContentEn.Trim();
        tip.ContentMy = request.ContentMy.Trim();
        tip.CoverMediaId = request.CoverMediaId;
        tip.GalleryMediaIds = CatalogWorkflow.CleanGuids(request.GalleryMediaIds);

        if (status == ListingStatus.Published && tip.Status != ListingStatus.Published)
        {
            tip.PublishedAt = clock.UtcNow;
        }
        tip.Status = status;

        regionalTipRepository.Update(tip);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<MutationResultDto>.Success(new MutationResultDto(tip.Id, tip.Status.ToString(), tip.Version));
    }

    private static Result ValidateTipRequest(
        WriteRegionalTipRequest request,
        out RegionalTipType tipType,
        out ListingStatus status)
    {
        tipType = RegionalTipType.General;
        status = ListingStatus.Draft;

        if (request.RegionId == Guid.Empty)
        {
            return Result.Failure(AppError.Validation("missing_region_id", "region_id is required."));
        }

        if (string.IsNullOrWhiteSpace(request.TitleEn) || string.IsNullOrWhiteSpace(request.TitleMy) ||
            string.IsNullOrWhiteSpace(request.ContentEn) || string.IsNullOrWhiteSpace(request.ContentMy))
        {
            return Result.Failure(AppError.Validation("bilingual_content_required", "English and Myanmar title and content are required."));
        }

        if (!Enum.TryParse(request.TipType, ignoreCase: true, out tipType))
        {
            return Result.Failure(AppError.Validation("invalid_tip_type", "Unknown regional tip type."));
        }

        if (!Enum.TryParse(request.Status, ignoreCase: true, out status))
        {
            return Result.Failure(AppError.Validation("invalid_status", "Unknown regional tip status."));
        }

        return Result.Success();
    }

    private async Task<(ICatalogListing Listing, Action MarkUpdated)?> FindListingWithUpdaterAsync(
        string kind,
        Guid id,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(kind)) return null;

        switch (kind.Trim().ToLowerInvariant())
        {
            case "hotel" or "accommodation" or "property":
                var hotel = await hotelRepository.GetPropertyByIdAsync(id, false, ct);
                return hotel is null ? null : (hotel, () => hotelRepository.UpdateProperty(hotel));

            case "touroperator" or "operator":
                var op = await tourRepository.GetOperatorProfileByIdAsync(id, ct);
                return op is null ? null : (op, () => tourRepository.UpdateOperatorProfile(op));

            case "tourpackage" or "package":
                var pkg = await tourRepository.GetPackageByIdAsync(id, ct);
                return pkg is null ? null : (pkg, () => tourRepository.UpdatePackage(pkg));

            case "tourguide" or "guide":
                var guide = await guideRepository.GetByIdAsync(id, ct);
                return guide is null ? null : (guide, () => guideRepository.Update(guide));

            case "dining" or "restaurant":
                var dining = await diningRepository.GetByIdAsync(id, ct);
                return dining is null ? null : (dining, () => diningRepository.Update(dining));

            case "wellness":
                var wellness = await wellnessRepository.GetByIdAsync(id, ct);
                return wellness is null ? null : (wellness, () => wellnessRepository.Update(wellness));

            case "nightlife":
                var nightlife = await nightlifeRepository.GetByIdAsync(id, ct);
                return nightlife is null ? null : (nightlife, () => nightlifeRepository.Update(nightlife));

            case "groundtransport" or "transport":
                var transport = await groundTransportRepository.GetByIdAsync(id, ct);
                return transport is null ? null : (transport, () => groundTransportRepository.Update(transport));

            case "retail" or "souvenir":
                var retail = await retailRepository.GetByIdAsync(id, ct);
                return retail is null ? null : (retail, () => retailRepository.Update(retail));

            case "eventorganizer" or "event":
                var ev = await eventOrganizerRepository.GetByIdAsync(id, ct);
                return ev is null ? null : (ev, () => eventOrganizerRepository.Update(ev));

            default:
                return null;
        }
    }

    private static CatalogReviewQueueItemDto ToQueueItem(string kind, ICatalogListing item) =>
        new(kind, item.Id, item.OrganizationId, item.RegionId, item.NameEn, item.NameMy, item.Status.ToString(), item.SubmittedAt, item.Version);
}
