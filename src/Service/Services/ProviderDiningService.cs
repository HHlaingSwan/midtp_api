using Idtp.Entity.Common;
using Idtp.Entity.Entities;
using Idtp.Entity.Enums;
using Idtp.Service.Common.Interfaces;
using Idtp.Service.Dtos;
using Idtp.Service.Dtos.Catalog;
using Idtp.Service.Interfaces.Repositories;
using Idtp.Service.Interfaces.Services;

namespace Idtp.Service.Services;

public sealed class ProviderDiningService(
    IDiningRepository diningRepository,
    IOrganizationAccessGuard accessGuard,
    IAuditService auditService,
    ICacheService cacheService,
    IUnitOfWork unitOfWork,
    IClock clock) : IProviderDiningService
{
    public async Task<Result<IReadOnlyList<DiningListingDto>>> ListAsync(Guid userId, Guid organizationId, CancellationToken ct = default)
    {
        var access = await accessGuard.AuthorizeAsync(userId, organizationId, StakeholderCategory.Dining, cancellationToken: ct);
        if (access.IsFailure) return Result<IReadOnlyList<DiningListingDto>>.Failure(access.Error!.Value);

        var items = await diningRepository.ListByOrganizationAsync(organizationId, ct);
        return Result<IReadOnlyList<DiningListingDto>>.Success(items.Select(x => x.ToDto()).ToArray());
    }

    public async Task<Result<DiningListingDto>> GetAsync(Guid userId, Guid organizationId, Guid id, CancellationToken ct = default)
    {
        var access = await accessGuard.AuthorizeAsync(userId, organizationId, StakeholderCategory.Dining, cancellationToken: ct);
        if (access.IsFailure) return Result<DiningListingDto>.Failure(access.Error!.Value);

        var entity = await diningRepository.GetByIdAsync(id, ct);
        return entity is null || entity.OrganizationId != organizationId
            ? Result<DiningListingDto>.Failure(AppError.NotFound("dining_not_found", "Dining listing was not found."))
            : Result<DiningListingDto>.Success(entity.ToDto());
    }

    public async Task<Result<DiningListingDto>> CreateAsync(Guid userId, Guid organizationId, WriteDiningListingRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var access = await accessGuard.AuthorizeAsync(userId, organizationId, StakeholderCategory.Dining, OrganizationPermissions.CatalogEdit, cancellationToken: ct);
        if (access.IsFailure) return Result<DiningListingDto>.Failure(access.Error!.Value);
        if (ValidateWriteRequest(request) is { } validationError)
            return Result<DiningListingDto>.Failure(validationError);
        if ((await diningRepository.ListByOrganizationAsync(organizationId, ct)).Count >= 1)
            return Result<DiningListingDto>.Failure(AppError.Conflict("listing_limit_reached", "Currently each business account is limited to 1 primary listing."));

        var entity = new DiningListing
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            Status = ListingStatus.Draft,
            NameEn = request.NameEn.Trim(),
            NameMy = request.NameMy.Trim(),
            CreatedAt = clock.UtcNow
        };

        ApplyFields(entity, request);
        diningRepository.Add(entity);
        await unitOfWork.SaveChangesAsync(ct);
        return Result<DiningListingDto>.Success(entity.ToDto());
    }

    public async Task<Result<DiningListingDto>> UpdateAsync(Guid userId, Guid organizationId, Guid id, WriteDiningListingRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var access = await accessGuard.AuthorizeAsync(userId, organizationId, StakeholderCategory.Dining, OrganizationPermissions.CatalogEdit, cancellationToken: ct);
        if (access.IsFailure) return Result<DiningListingDto>.Failure(access.Error!.Value);
        if (ValidateWriteRequest(request) is { } validationError)
            return Result<DiningListingDto>.Failure(validationError);

        var entity = await diningRepository.GetByIdAsync(id, ct);
        if (entity is null || entity.OrganizationId != organizationId)
            return Result<DiningListingDto>.Failure(AppError.NotFound("dining_not_found", "Dining listing was not found."));
        if (ConcurrencyGuard.Check(entity, request.ExpectedVersion) is { } conflict)
            return Result<DiningListingDto>.Failure(conflict);

        entity.NameEn = request.NameEn.Trim();
        entity.NameMy = request.NameMy.Trim();
        entity.UpdatedAt = clock.UtcNow;
        ApplyFields(entity, request);
        diningRepository.Update(entity);
        await unitOfWork.SaveChangesAsync(ct);

        if (entity.Status == ListingStatus.Published)
        {
            await cacheService.BumpNamespaceVersionAsync(CacheNamespaces.Catalog, ct);
        }

        return Result<DiningListingDto>.Success(entity.ToDto());
    }

    public async Task<Result<DiningListingDto>> SubmitAsync(Guid userId, Guid organizationId, Guid id, CancellationToken ct = default)
    {
        var access = await accessGuard.AuthorizeAsync(userId, organizationId, StakeholderCategory.Dining, OrganizationPermissions.CatalogSubmit, requireVerifiedOrganization: true, ct);
        if (access.IsFailure) return Result<DiningListingDto>.Failure(access.Error!.Value);

        var entity = await diningRepository.GetByIdAsync(id, ct);
        if (entity is null || entity.OrganizationId != organizationId)
            return Result<DiningListingDto>.Failure(AppError.NotFound("dining_not_found", "Dining listing was not found."));

        if (ValidateSubmissionReadiness(entity) is { } readinessError)
            return Result<DiningListingDto>.Failure(readinessError);

        var transition = CatalogWorkflow.SubmitForReview(entity, clock.UtcNow);
        if (transition.IsFailure) return Result<DiningListingDto>.Failure(transition.Error!.Value);

        diningRepository.Update(entity);
        auditService.Record(userId, "catalog.submitted", "Dining", entity.Id.ToString("D"), details: new { entity.NameEn });
        await unitOfWork.SaveChangesAsync(ct);
        return Result<DiningListingDto>.Success(entity.ToDto());
    }

    public async Task<Result<DiningListingDto>> WithdrawAsync(Guid userId, Guid organizationId, Guid id, CancellationToken ct = default)
    {
        var access = await accessGuard.AuthorizeAsync(userId, organizationId, StakeholderCategory.Dining, OrganizationPermissions.CatalogSubmit, cancellationToken: ct);
        if (access.IsFailure) return Result<DiningListingDto>.Failure(access.Error!.Value);

        var entity = await diningRepository.GetByIdAsync(id, ct);
        if (entity is null || entity.OrganizationId != organizationId)
            return Result<DiningListingDto>.Failure(AppError.NotFound("dining_not_found", "Dining listing was not found."));

        var wasPublished = entity.Status == ListingStatus.Published;
        var transition = CatalogWorkflow.WithdrawSubmission(entity);
        if (transition.IsFailure) return Result<DiningListingDto>.Failure(transition.Error!.Value);

        diningRepository.Update(entity);
        auditService.Record(userId, "catalog.withdrawn", "Dining", entity.Id.ToString("D"), details: new { entity.NameEn });
        await unitOfWork.SaveChangesAsync(ct);

        if (wasPublished)
        {
            await cacheService.BumpNamespaceVersionAsync(CacheNamespaces.Catalog, ct);
        }

        return Result<DiningListingDto>.Success(entity.ToDto());
    }

    private static AppError? ValidateWriteRequest(WriteDiningListingRequest r)
    {
        if (string.IsNullOrWhiteSpace(r.NameEn) || string.IsNullOrWhiteSpace(r.NameMy))
            return AppError.Validation("missing_names", "Both English and Myanmar restaurant names are required.");
        if (!r.RegionId.HasValue || r.RegionId.Value == Guid.Empty)
            return AppError.Validation("region_required", "State / Region (region_id) is required.");
        if (r.ShortTeaserEn is { Length: > 250 } || r.ShortTeaserMy is { Length: > 250 })
            return AppError.Validation("short_teaser_too_long", "Short teaser cannot exceed 250 characters.");
        if (r.SeatingCapacity.HasValue && r.SeatingCapacity.Value < 1)
            return AppError.Validation("invalid_seating_capacity", "Seating capacity must be at least 1.");
        if (r.HasPrivateDiningRooms && r.PrivateDiningRoomCount.HasValue && r.PrivateDiningRoomCount.Value < 1)
            return AppError.Validation("invalid_private_rooms", "Private dining room count must be at least 1 when enabled.");
        return null;
    }

    private static AppError? ValidateSubmissionReadiness(DiningListing e)
    {
        var missing = new List<string>();
        if (string.IsNullOrWhiteSpace(e.NameEn) || string.IsNullOrWhiteSpace(e.NameMy) || !e.RegionId.HasValue)
            missing.Add("Restaurant Name (EN/MY) & State/Region");
        if (string.IsNullOrWhiteSpace(e.EstablishmentCategory))
            missing.Add("Dining Establishment Category");
        if (!e.LogoMediaId.HasValue || e.LogoMediaId.Value == Guid.Empty)
            missing.Add("Restaurant Logo");
        if (!e.CoverMediaId.HasValue || e.CoverMediaId.Value == Guid.Empty)
            missing.Add("High-Resolution Cover / Frontage Photo");
        if (string.IsNullOrWhiteSpace(e.LicenseNumber) || !e.LicenseExpiryDate.HasValue || !e.LicenseMediaId.HasValue)
            missing.Add("FDA / Municipal Food Handling License (Number, Expiry Date & License Photo)");
        if ((e.InteriorMediaIds?.Length ?? 0) < 3)
            missing.Add($"Dining Area & Interior Ambiance Photos ({e.InteriorMediaIds?.Length ?? 0} / 3 minimum)");
        if ((e.DishMediaIds?.Length ?? 0) < 5)
            missing.Add($"Top Signature Dishes & Drinks Photos ({e.DishMediaIds?.Length ?? 0} / 5 minimum)");

        return missing.Count > 0
            ? AppError.Validation("submission_incomplete", $"Please complete required onboarding items before submitting: {string.Join(", ", missing)}.")
            : null;
    }

    private static void ApplyFields(DiningListing e, WriteDiningListingRequest r)
    {
        e.RegionId = r.RegionId;
        e.TownshipId = r.TownshipId;
        e.EstablishmentCategory = CatalogWorkflow.TrimOrNull(r.EstablishmentCategory);
        e.ShortTeaserEn = CatalogWorkflow.TrimOrNull(r.ShortTeaserEn);
        e.ShortTeaserMy = CatalogWorkflow.TrimOrNull(r.ShortTeaserMy);
        e.DescriptionEn = CatalogWorkflow.TrimOrNull(r.DescriptionEn);
        e.DescriptionMy = CatalogWorkflow.TrimOrNull(r.DescriptionMy);
        e.CuisineTypes = CatalogWorkflow.CleanStrings(r.CuisineTypes);
        e.MealTypes = CatalogWorkflow.CleanStrings(r.MealTypes);
        e.DietaryOptions = CatalogWorkflow.CleanStrings(r.DietaryOptions);
        e.Amenities = CatalogWorkflow.CleanStrings(r.Amenities);
        e.PaymentMethods = CatalogWorkflow.CleanStrings(r.PaymentMethods);
        e.PriceLevel = CatalogWorkflow.TrimOrNull(r.PriceLevel);
        e.SeatingCapacity = r.SeatingCapacity;
        e.HasPrivateDiningRooms = r.HasPrivateDiningRooms;
        e.PrivateDiningRoomCount = r.HasPrivateDiningRooms ? r.PrivateDiningRoomCount : null;
        e.ReservationPolicy = CatalogWorkflow.TrimOrNull(r.ReservationPolicy);
        e.ReservationAvailable = !string.IsNullOrWhiteSpace(e.ReservationPolicy)
            ? !string.Equals(e.ReservationPolicy, "walk_ins_only", StringComparison.OrdinalIgnoreCase)
            : (r.ReservationAvailable ?? false);
        e.OpeningHoursJson = CatalogWorkflow.TrimOrNull(r.OpeningHoursJson);
        e.AddressEn = CatalogWorkflow.TrimOrNull(r.AddressEn);
        e.AddressMy = CatalogWorkflow.TrimOrNull(r.AddressMy);
        e.Latitude = r.Latitude;
        e.Longitude = r.Longitude;
        e.Phone = CatalogWorkflow.TrimOrNull(r.Phone);
        e.Email = CatalogWorkflow.TrimOrNull(r.Email);
        e.Website = CatalogWorkflow.TrimOrNull(r.Website);
        e.LicenseNumber = CatalogWorkflow.TrimOrNull(r.LicenseNumber);
        e.LicenseExpiryDate = r.LicenseExpiryDate;
        e.LogoMediaId = r.LogoMediaId;
        e.CoverMediaId = r.CoverMediaId;
        e.LicenseMediaId = r.LicenseMediaId;
        e.InteriorMediaIds = CatalogWorkflow.CleanGuids(r.InteriorMediaIds);
        e.DishMediaIds = CatalogWorkflow.CleanGuids(r.DishMediaIds);
        e.MenuMediaIds = CatalogWorkflow.CleanGuids(r.MenuMediaIds);

        var explicitGallery = CatalogWorkflow.CleanGuids(r.GalleryMediaIds);
        e.GalleryMediaIds = explicitGallery.Length > 0
            ? explicitGallery
            : e.InteriorMediaIds.Concat(e.DishMediaIds).Distinct().ToArray();
    }
}
