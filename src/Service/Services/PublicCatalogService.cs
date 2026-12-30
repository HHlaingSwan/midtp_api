using Idtp.Entity.Common;
using Idtp.Entity.Enums;
using Idtp.Entity.ValueObjects;
using Idtp.Service.Common.Interfaces;
using Idtp.Service.Common.Models;
using Idtp.Service.Dtos;
using Idtp.Service.Dtos.Catalog;
using Idtp.Service.Interfaces.Repositories;
using Idtp.Service.Interfaces.Services;

namespace Idtp.Service.Services;

public sealed class PublicCatalogService(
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
    IOrganizationRepository organizationRepository,
    ICacheService cacheService) : IPublicCatalogService
{
    private static readonly TimeSpan CatalogCacheTtl = TimeSpan.FromMinutes(5);

    public Task<Result<IReadOnlyList<PublicCatalogCardDto>>> ListFeaturedAsync(
        string? listingKind,
        string? locale,
        CancellationToken cancellationToken = default)
    {
        var normKind = listingKind?.Trim().ToLowerInvariant() ?? "all";
        var normLocale = LocaleCode.ResolveOrDefault(locale);

        return cacheService.GetOrCreateSuccessAsync<IReadOnlyList<PublicCatalogCardDto>>(
            CacheNamespaces.Catalog,
            $"featured:{normKind}:{normLocale}",
            CatalogCacheTtl,
            ct => LoadFeaturedCoreAsync(listingKind, normLocale == "my", ct),
            cancellationToken);
    }

    private async Task<Result<IReadOnlyList<PublicCatalogCardDto>>> LoadFeaturedCoreAsync(
        string? listingKind,
        bool isMy,
        CancellationToken cancellationToken)
    {
        var cards = new List<PublicCatalogCardDto>();

        bool Wants(string kind) =>
            string.IsNullOrWhiteSpace(listingKind) ||
            string.Equals(listingKind, kind, StringComparison.OrdinalIgnoreCase);

        if (Wants("Hotel"))
        {
            var (hotels, _) = await hotelRepository.SearchPublishedAsync(null, null, null, null, null, featuredOnly: true, 0, 50, cancellationToken);
            foreach (var h in hotels)
            {
                var lowestRoom = h.RoomTypes.OrderBy(r => r.BasePrice).FirstOrDefault();
                cards.Add(new PublicCatalogCardDto(
                    "Hotel", h.Id, h.OrganizationId, h.RegionId, h.TownshipId,
                    isMy ? h.NameMy : h.NameEn, h.NameEn, h.NameMy,
                    isMy ? h.DescriptionMy : h.DescriptionEn,
                    lowestRoom?.BasePrice, lowestRoom?.Currency,
                    h.IsFeatured, h.FeaturedOrder, h.CoverMediaId));
            }
        }

        if (Wants("TourPackage"))
        {
            var (packages, _) = await tourRepository.SearchPublishedPackagesAsync(null, null, null, null, featuredOnly: true, 0, 50, cancellationToken);
            foreach (var p in packages)
            {
                cards.Add(new PublicCatalogCardDto(
                    "TourPackage", p.Id, p.OrganizationId, p.RegionId, p.TownshipId,
                    isMy ? p.NameMy : p.NameEn, p.NameEn, p.NameMy,
                    isMy ? p.DescriptionMy : p.DescriptionEn,
                    p.PriceAmount, p.Currency,
                    p.IsFeatured, p.FeaturedOrder, p.CoverMediaId));
            }
        }

        if (Wants("TourGuide"))
        {
            var (guides, _) = await guideRepository.SearchPublishedAsync(null, null, null, featuredOnly: true, 0, 50, cancellationToken);
            foreach (var g in guides)
            {
                cards.Add(new PublicCatalogCardDto(
                    "TourGuide", g.Id, g.OrganizationId, g.RegionId, g.TownshipId,
                    isMy ? g.NameMy : g.NameEn, g.NameEn, g.NameMy,
                    isMy ? g.DescriptionMy : g.DescriptionEn,
                    g.DailyRate, g.Currency,
                    g.IsFeatured, g.FeaturedOrder, g.CoverMediaId));
            }
        }

        if (Wants("TourOperator"))
        {
            var (ops, _) = await tourRepository.SearchPublishedOperatorsAsync(null, null, featuredOnly: true, 0, 50, cancellationToken);
            foreach (var o in ops)
            {
                cards.Add(new PublicCatalogCardDto(
                    "TourOperator", o.Id, o.OrganizationId, o.RegionId, o.TownshipId,
                    isMy ? o.NameMy : o.NameEn, o.NameEn, o.NameMy,
                    isMy ? o.DescriptionMy : o.DescriptionEn,
                    null, null,
                    o.IsFeatured, o.FeaturedOrder, o.CoverMediaId));
            }
        }

        if (Wants("Dining"))
        {
            var (items, _) = await diningRepository.SearchPublishedAsync(null, null, featuredOnly: true, 0, 50, cancellationToken);
            foreach (var x in items)
            {
                cards.Add(new PublicCatalogCardDto(
                    "Dining", x.Id, x.OrganizationId, x.RegionId, x.TownshipId,
                    isMy ? x.NameMy : x.NameEn, x.NameEn, x.NameMy,
                    isMy ? x.DescriptionMy : x.DescriptionEn,
                    null, null, x.IsFeatured, x.FeaturedOrder, x.CoverMediaId));
            }
        }

        if (Wants("Wellness"))
        {
            var (items, _) = await wellnessRepository.SearchPublishedAsync(null, null, featuredOnly: true, 0, 50, cancellationToken);
            foreach (var x in items)
            {
                cards.Add(new PublicCatalogCardDto(
                    "Wellness", x.Id, x.OrganizationId, x.RegionId, x.TownshipId,
                    isMy ? x.NameMy : x.NameEn, x.NameEn, x.NameMy,
                    isMy ? x.DescriptionMy : x.DescriptionEn,
                    x.StartingPrice, x.Currency, x.IsFeatured, x.FeaturedOrder, x.CoverMediaId));
            }
        }

        if (Wants("Nightlife"))
        {
            var (items, _) = await nightlifeRepository.SearchPublishedAsync(null, null, featuredOnly: true, 0, 50, cancellationToken);
            foreach (var x in items)
            {
                cards.Add(new PublicCatalogCardDto(
                    "Nightlife", x.Id, x.OrganizationId, x.RegionId, x.TownshipId,
                    isMy ? x.NameMy : x.NameEn, x.NameEn, x.NameMy,
                    isMy ? x.DescriptionMy : x.DescriptionEn,
                    x.EntryFee, x.Currency, x.IsFeatured, x.FeaturedOrder, x.CoverMediaId));
            }
        }

        if (Wants("GroundTransport"))
        {
            var (items, _) = await groundTransportRepository.SearchPublishedAsync(null, null, featuredOnly: true, 0, 50, cancellationToken);
            foreach (var x in items)
            {
                cards.Add(new PublicCatalogCardDto(
                    "GroundTransport", x.Id, x.OrganizationId, x.RegionId, x.TownshipId,
                    isMy ? x.NameMy : x.NameEn, x.NameEn, x.NameMy,
                    isMy ? x.DescriptionMy : x.DescriptionEn,
                    x.StartingDailyRate, x.Currency, x.IsFeatured, x.FeaturedOrder, x.CoverMediaId));
            }
        }

        if (Wants("Retail"))
        {
            var (items, _) = await retailRepository.SearchPublishedAsync(null, null, featuredOnly: true, 0, 50, cancellationToken);
            foreach (var x in items)
            {
                cards.Add(new PublicCatalogCardDto(
                    "Retail", x.Id, x.OrganizationId, x.RegionId, x.TownshipId,
                    isMy ? x.NameMy : x.NameEn, x.NameEn, x.NameMy,
                    isMy ? x.DescriptionMy : x.DescriptionEn,
                    null, null, x.IsFeatured, x.FeaturedOrder, x.CoverMediaId));
            }
        }

        if (Wants("EventOrganizer"))
        {
            var (items, _) = await eventOrganizerRepository.SearchPublishedAsync(null, null, featuredOnly: true, 0, 50, cancellationToken);
            foreach (var x in items)
            {
                cards.Add(new PublicCatalogCardDto(
                    "EventOrganizer", x.Id, x.OrganizationId, x.RegionId, x.TownshipId,
                    isMy ? x.NameMy : x.NameEn, x.NameEn, x.NameMy,
                    isMy ? x.DescriptionMy : x.DescriptionEn,
                    null, null, x.IsFeatured, x.FeaturedOrder, x.CoverMediaId));
            }
        }

        var ordered = cards.OrderBy(c => c.FeaturedOrder ?? int.MaxValue).ToArray();
        return Result<IReadOnlyList<PublicCatalogCardDto>>.Success(ordered);
    }

    public async Task<Result<PagedResponse<PropertyDto>>> SearchHotelsAsync(
        Guid? regionId,
        string? propertyType,
        int? minStars,
        string? amenity,
        string? search,
        bool? featuredOnly,
        PaginationParams pagination,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pagination);

        AccommodationType? parsedType = null;
        if (!string.IsNullOrWhiteSpace(propertyType))
        {
            if (!Enum.TryParse<AccommodationType>(propertyType, true, out var pt))
            {
                return Result<PagedResponse<PropertyDto>>.Failure(
                    AppError.Validation("invalid_property_type", "Unknown accommodation property type."));
            }
            parsedType = pt;
        }

        var key = $"hotels:{regionId}:{parsedType}:{minStars}:{amenity?.Trim()}:{search?.Trim()}:{featuredOnly}:{pagination.Page}:{pagination.PageSize}";
        return await cacheService.GetOrCreateSuccessAsync(
            CacheNamespaces.Catalog,
            key,
            CatalogCacheTtl,
            async ct =>
            {
                var (items, total) = await hotelRepository.SearchPublishedAsync(
                    regionId, parsedType, minStars, amenity?.Trim(), search?.Trim(), featuredOnly,
                    pagination.Offset, pagination.PageSize, ct);

                return Result<PagedResponse<PropertyDto>>.Success(
                    new PagedResponse<PropertyDto>(items.Select(x => x.ToDto()).ToArray(), total, pagination.Page, pagination.PageSize));
            },
            cancellationToken);
    }

    public Task<Result<PropertyDto>> GetPublishedHotelAsync(Guid id, CancellationToken cancellationToken = default) =>
        cacheService.GetOrCreateSuccessAsync(
            CacheNamespaces.Catalog,
            $"hotel:{id}",
            CatalogCacheTtl,
            async ct =>
            {
                var hotel = await hotelRepository.GetPropertyByIdAsync(id, includeRooms: true, ct);
                if (hotel is null || hotel.Status != ListingStatus.Published || !await IsOrganizationVerifiedAsync(hotel.OrganizationId, ct))
                {
                    return Result<PropertyDto>.Failure(AppError.NotFound("hotel_not_found", "Published hotel was not found."));
                }
                return Result<PropertyDto>.Success(hotel.ToDto());
            },
            cancellationToken);

    public Task<Result<PagedResponse<TourOperatorProfileDto>>> SearchTourOperatorsAsync(
        Guid? regionId,
        string? search,
        bool? featuredOnly,
        PaginationParams pagination,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pagination);

        return cacheService.GetOrCreateSuccessAsync(
            CacheNamespaces.Catalog,
            $"operators:{regionId}:{search?.Trim()}:{featuredOnly}:{pagination.Page}:{pagination.PageSize}",
            CatalogCacheTtl,
            async ct =>
            {
                var (items, total) = await tourRepository.SearchPublishedOperatorsAsync(
                    regionId, search?.Trim(), featuredOnly,
                    pagination.Offset, pagination.PageSize, ct);

                return Result<PagedResponse<TourOperatorProfileDto>>.Success(
                    new PagedResponse<TourOperatorProfileDto>(items.Select(x => x.ToDto()).ToArray(), total, pagination.Page, pagination.PageSize));
            },
            cancellationToken);
    }

    public Task<Result<TourOperatorProfileDto>> GetPublishedTourOperatorAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        cacheService.GetOrCreateSuccessAsync(
            CacheNamespaces.Catalog,
            $"operator:{id}",
            CatalogCacheTtl,
            async ct =>
            {
                var profile = await tourRepository.GetOperatorProfileByIdAsync(id, ct);
                if (profile is null || profile.Status != ListingStatus.Published || !await IsOrganizationVerifiedAsync(profile.OrganizationId, ct))
                {
                    return Result<TourOperatorProfileDto>.Failure(AppError.NotFound("tour_operator_not_found", "Published tour operator was not found."));
                }
                return Result<TourOperatorProfileDto>.Success(profile.ToDto());
            },
            cancellationToken);

    public Task<Result<PagedResponse<TourPackageDto>>> SearchTourPackagesAsync(
        Guid? regionId,
        int? maxDurationDays,
        decimal? maxPrice,
        string? search,
        bool? featuredOnly,
        PaginationParams pagination,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pagination);

        return cacheService.GetOrCreateSuccessAsync(
            CacheNamespaces.Catalog,
            $"packages:{regionId}:{maxDurationDays}:{maxPrice}:{search?.Trim()}:{featuredOnly}:{pagination.Page}:{pagination.PageSize}",
            CatalogCacheTtl,
            async ct =>
            {
                var (items, total) = await tourRepository.SearchPublishedPackagesAsync(
                    regionId, maxDurationDays, maxPrice, search?.Trim(), featuredOnly,
                    pagination.Offset, pagination.PageSize, ct);

                return Result<PagedResponse<TourPackageDto>>.Success(
                    new PagedResponse<TourPackageDto>(items.Select(x => x.ToDto()).ToArray(), total, pagination.Page, pagination.PageSize));
            },
            cancellationToken);
    }

    public Task<Result<TourPackageDto>> GetPublishedTourPackageAsync(Guid id, CancellationToken cancellationToken = default) =>
        cacheService.GetOrCreateSuccessAsync(
            CacheNamespaces.Catalog,
            $"package:{id}",
            CatalogCacheTtl,
            async ct =>
            {
                var pkg = await tourRepository.GetPackageByIdAsync(id, ct);
                if (pkg is null || pkg.Status != ListingStatus.Published || !await IsOrganizationVerifiedAsync(pkg.OrganizationId, ct))
                {
                    return Result<TourPackageDto>.Failure(AppError.NotFound("tour_package_not_found", "Published tour package was not found."));
                }
                return Result<TourPackageDto>.Success(pkg.ToDto());
            },
            cancellationToken);

    public Task<Result<PagedResponse<GuideProfileDto>>> SearchGuidesAsync(
        Guid? regionId,
        string? language,
        string? search,
        bool? featuredOnly,
        PaginationParams pagination,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pagination);

        return cacheService.GetOrCreateSuccessAsync(
            CacheNamespaces.Catalog,
            $"guides:{regionId}:{language?.Trim()}:{search?.Trim()}:{featuredOnly}:{pagination.Page}:{pagination.PageSize}",
            CatalogCacheTtl,
            async ct =>
            {
                var (items, total) = await guideRepository.SearchPublishedAsync(
                    regionId, language?.Trim(), search?.Trim(), featuredOnly,
                    pagination.Offset, pagination.PageSize, ct);

                return Result<PagedResponse<GuideProfileDto>>.Success(
                    new PagedResponse<GuideProfileDto>(items.Select(x => x.ToDto()).ToArray(), total, pagination.Page, pagination.PageSize));
            },
            cancellationToken);
    }

    public Task<Result<GuideProfileDto>> GetPublishedGuideAsync(Guid id, CancellationToken cancellationToken = default) =>
        cacheService.GetOrCreateSuccessAsync(
            CacheNamespaces.Catalog,
            $"guide:{id}",
            CatalogCacheTtl,
            async ct =>
            {
                var guide = await guideRepository.GetByIdAsync(id, ct);
                if (guide is null || guide.Status != ListingStatus.Published || !await IsOrganizationVerifiedAsync(guide.OrganizationId, ct))
                {
                    return Result<GuideProfileDto>.Failure(AppError.NotFound("guide_not_found", "Published guide was not found."));
                }
                return Result<GuideProfileDto>.Success(guide.ToDto());
            },
            cancellationToken);

    public Task<Result<PagedResponse<DiningListingDto>>> SearchDiningAsync(Guid? regionId, string? search, PaginationParams pagination, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(pagination);
        return cacheService.GetOrCreateSuccessAsync(
            CacheNamespaces.Catalog,
            $"dining:list:{regionId}:{search?.Trim()}:{pagination.Page}:{pagination.PageSize}",
            CatalogCacheTtl,
            async token =>
            {
                var (items, total) = await diningRepository.SearchPublishedAsync(regionId, search?.Trim(), featuredOnly: null, pagination.Offset, pagination.PageSize, token);
                return Result<PagedResponse<DiningListingDto>>.Success(new(items.Select(x => x.ToDto()).ToArray(), total, pagination.Page, pagination.PageSize));
            },
            ct);
    }

    public Task<Result<DiningListingDto>> GetPublishedDiningAsync(Guid id, CancellationToken ct = default) =>
        cacheService.GetOrCreateSuccessAsync(
            CacheNamespaces.Catalog,
            $"dining:{id}",
            CatalogCacheTtl,
            async token =>
            {
                var item = await diningRepository.GetByIdAsync(id, token);
                return item is null || item.Status != ListingStatus.Published || item.Organization is not { Status: OrganizationStatus.Verified }
                    ? Result<DiningListingDto>.Failure(AppError.NotFound("dining_not_found", "Published dining listing was not found."))
                    : Result<DiningListingDto>.Success(item.ToDto());
            },
            ct);

    public Task<Result<PagedResponse<WellnessListingDto>>> SearchWellnessAsync(Guid? regionId, string? search, PaginationParams pagination, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(pagination);
        return cacheService.GetOrCreateSuccessAsync(
            CacheNamespaces.Catalog,
            $"wellness:list:{regionId}:{search?.Trim()}:{pagination.Page}:{pagination.PageSize}",
            CatalogCacheTtl,
            async token =>
            {
                var (items, total) = await wellnessRepository.SearchPublishedAsync(regionId, search?.Trim(), featuredOnly: null, pagination.Offset, pagination.PageSize, token);
                return Result<PagedResponse<WellnessListingDto>>.Success(new(items.Select(x => x.ToDto()).ToArray(), total, pagination.Page, pagination.PageSize));
            },
            ct);
    }

    public Task<Result<WellnessListingDto>> GetPublishedWellnessAsync(Guid id, CancellationToken ct = default) =>
        cacheService.GetOrCreateSuccessAsync(
            CacheNamespaces.Catalog,
            $"wellness:{id}",
            CatalogCacheTtl,
            async token =>
            {
                var item = await wellnessRepository.GetByIdAsync(id, token);
                return item is null || item.Status != ListingStatus.Published
                    ? Result<WellnessListingDto>.Failure(AppError.NotFound("wellness_not_found", "Published wellness listing was not found."))
                    : Result<WellnessListingDto>.Success(item.ToDto());
            },
            ct);

    public Task<Result<PagedResponse<NightlifeListingDto>>> SearchNightlifeAsync(Guid? regionId, string? search, PaginationParams pagination, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(pagination);
        return cacheService.GetOrCreateSuccessAsync(
            CacheNamespaces.Catalog,
            $"nightlife:list:{regionId}:{search?.Trim()}:{pagination.Page}:{pagination.PageSize}",
            CatalogCacheTtl,
            async token =>
            {
                var (items, total) = await nightlifeRepository.SearchPublishedAsync(regionId, search?.Trim(), featuredOnly: null, pagination.Offset, pagination.PageSize, token);
                return Result<PagedResponse<NightlifeListingDto>>.Success(new(items.Select(x => x.ToDto()).ToArray(), total, pagination.Page, pagination.PageSize));
            },
            ct);
    }

    public Task<Result<NightlifeListingDto>> GetPublishedNightlifeAsync(Guid id, CancellationToken ct = default) =>
        cacheService.GetOrCreateSuccessAsync(
            CacheNamespaces.Catalog,
            $"nightlife:{id}",
            CatalogCacheTtl,
            async token =>
            {
                var item = await nightlifeRepository.GetByIdAsync(id, token);
                return item is null || item.Status != ListingStatus.Published
                    ? Result<NightlifeListingDto>.Failure(AppError.NotFound("nightlife_not_found", "Published nightlife listing was not found."))
                    : Result<NightlifeListingDto>.Success(item.ToDto());
            },
            ct);

    public Task<Result<PagedResponse<GroundTransportListingDto>>> SearchGroundTransportAsync(Guid? regionId, string? search, PaginationParams pagination, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(pagination);
        return cacheService.GetOrCreateSuccessAsync(
            CacheNamespaces.Catalog,
            $"transport:list:{regionId}:{search?.Trim()}:{pagination.Page}:{pagination.PageSize}",
            CatalogCacheTtl,
            async token =>
            {
                var (items, total) = await groundTransportRepository.SearchPublishedAsync(regionId, search?.Trim(), featuredOnly: null, pagination.Offset, pagination.PageSize, token);
                return Result<PagedResponse<GroundTransportListingDto>>.Success(new(items.Select(x => x.ToDto()).ToArray(), total, pagination.Page, pagination.PageSize));
            },
            ct);
    }

    public Task<Result<GroundTransportListingDto>> GetPublishedGroundTransportAsync(Guid id, CancellationToken ct = default) =>
        cacheService.GetOrCreateSuccessAsync(
            CacheNamespaces.Catalog,
            $"transport:{id}",
            CatalogCacheTtl,
            async token =>
            {
                var item = await groundTransportRepository.GetByIdAsync(id, token);
                return item is null || item.Status != ListingStatus.Published
                    ? Result<GroundTransportListingDto>.Failure(AppError.NotFound("transport_not_found", "Published ground transport listing was not found."))
                    : Result<GroundTransportListingDto>.Success(item.ToDto());
            },
            ct);

    public Task<Result<PagedResponse<RetailListingDto>>> SearchRetailAsync(Guid? regionId, string? search, PaginationParams pagination, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(pagination);
        return cacheService.GetOrCreateSuccessAsync(
            CacheNamespaces.Catalog,
            $"retail:list:{regionId}:{search?.Trim()}:{pagination.Page}:{pagination.PageSize}",
            CatalogCacheTtl,
            async token =>
            {
                var (items, total) = await retailRepository.SearchPublishedAsync(regionId, search?.Trim(), featuredOnly: null, pagination.Offset, pagination.PageSize, token);
                return Result<PagedResponse<RetailListingDto>>.Success(new(items.Select(x => x.ToDto()).ToArray(), total, pagination.Page, pagination.PageSize));
            },
            ct);
    }

    public Task<Result<RetailListingDto>> GetPublishedRetailAsync(Guid id, CancellationToken ct = default) =>
        cacheService.GetOrCreateSuccessAsync(
            CacheNamespaces.Catalog,
            $"retail:{id}",
            CatalogCacheTtl,
            async token =>
            {
                var item = await retailRepository.GetByIdAsync(id, token);
                return item is null || item.Status != ListingStatus.Published
                    ? Result<RetailListingDto>.Failure(AppError.NotFound("retail_not_found", "Published retail listing was not found."))
                    : Result<RetailListingDto>.Success(item.ToDto());
            },
            ct);

    public Task<Result<PagedResponse<EventOrganizerListingDto>>> SearchEventOrganizersAsync(Guid? regionId, string? search, PaginationParams pagination, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(pagination);
        return cacheService.GetOrCreateSuccessAsync(
            CacheNamespaces.Catalog,
            $"events:list:{regionId}:{search?.Trim()}:{pagination.Page}:{pagination.PageSize}",
            CatalogCacheTtl,
            async token =>
            {
                var (items, total) = await eventOrganizerRepository.SearchPublishedAsync(regionId, search?.Trim(), featuredOnly: null, pagination.Offset, pagination.PageSize, token);
                return Result<PagedResponse<EventOrganizerListingDto>>.Success(new(items.Select(x => x.ToDto()).ToArray(), total, pagination.Page, pagination.PageSize));
            },
            ct);
    }

    public Task<Result<EventOrganizerListingDto>> GetPublishedEventOrganizerAsync(Guid id, CancellationToken ct = default) =>
        cacheService.GetOrCreateSuccessAsync(
            CacheNamespaces.Catalog,
            $"events:{id}",
            CatalogCacheTtl,
            async token =>
            {
                var item = await eventOrganizerRepository.GetByIdAsync(id, token);
                return item is null || item.Status != ListingStatus.Published
                    ? Result<EventOrganizerListingDto>.Failure(AppError.NotFound("event_organizer_not_found", "Published event organizer listing was not found."))
                    : Result<EventOrganizerListingDto>.Success(item.ToDto());
            },
            ct);

    public async Task<Result<PagedResponse<RegionalTipDto>>> SearchRegionalTipsAsync(
        Guid? regionId,
        string? tipType,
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
                return Result<PagedResponse<RegionalTipDto>>.Failure(
                    AppError.Validation("invalid_tip_type", "Unknown regional tip type."));
            }
            parsedType = tt;
        }

        var (items, total) = await regionalTipRepository.ListAsync(
            regionId, parsedType, ListingStatus.Published, search?.Trim(),
            pagination.Offset, pagination.PageSize, cancellationToken);

        return Result<PagedResponse<RegionalTipDto>>.Success(
            new PagedResponse<RegionalTipDto>(items.Select(t => t.ToDto()).ToArray(), total, pagination.Page, pagination.PageSize));
    }

    public async Task<Result<RegionalTipDto>> GetPublishedRegionalTipAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var tip = await regionalTipRepository.GetByIdAsync(id, cancellationToken);
        if (tip is null || tip.Status != ListingStatus.Published)
        {
            return Result<RegionalTipDto>.Failure(AppError.NotFound("regional_tip_not_found", "Published regional tip was not found."));
        }

        return Result<RegionalTipDto>.Success(tip.ToDto());
    }

    private async Task<bool> IsOrganizationVerifiedAsync(Guid organizationId, CancellationToken ct)
    {
        var org = await organizationRepository.GetByIdAsync(organizationId, ct);
        return org is not null && org.Status == OrganizationStatus.Verified;
    }
}
