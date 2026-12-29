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
        if (string.IsNullOrWhiteSpace(request.NameEn) || string.IsNullOrWhiteSpace(request.NameMy))
            return Result<DiningListingDto>.Failure(AppError.Validation("missing_names", "Both name_en and name_my are required."));
        if (!request.RegionId.HasValue || request.RegionId.Value == Guid.Empty)
            return Result<DiningListingDto>.Failure(AppError.Validation("region_required", "State / Region (region_id) is required."));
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
        if (string.IsNullOrWhiteSpace(request.NameEn) || string.IsNullOrWhiteSpace(request.NameMy))
            return Result<DiningListingDto>.Failure(AppError.Validation("missing_names", "Both name_en and name_my are required."));
        if (!request.RegionId.HasValue || request.RegionId.Value == Guid.Empty)
            return Result<DiningListingDto>.Failure(AppError.Validation("region_required", "State / Region (region_id) is required."));

        var entity = await diningRepository.GetByIdAsync(id, ct);
        if (entity is null || entity.OrganizationId != organizationId)
            return Result<DiningListingDto>.Failure(AppError.NotFound("dining_not_found", "Dining listing was not found."));
        if (ConcurrencyGuard.Check(entity, request.ExpectedVersion) is { } conflict)
            return Result<DiningListingDto>.Failure(conflict);

        entity.NameEn = request.NameEn.Trim();
        entity.NameMy = request.NameMy.Trim();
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

    private static void ApplyFields(DiningListing e, WriteDiningListingRequest r)
    {
        e.RegionId = r.RegionId;
        e.TownshipId = r.TownshipId;
        e.DescriptionEn = CatalogWorkflow.TrimOrNull(r.DescriptionEn);
        e.DescriptionMy = CatalogWorkflow.TrimOrNull(r.DescriptionMy);
        e.CuisineTypes = CatalogWorkflow.CleanStrings(r.CuisineTypes);
        e.MealTypes = CatalogWorkflow.CleanStrings(r.MealTypes);
        e.DietaryOptions = CatalogWorkflow.CleanStrings(r.DietaryOptions);
        e.PriceLevel = CatalogWorkflow.TrimOrNull(r.PriceLevel);
        e.SeatingCapacity = r.SeatingCapacity;
        e.ReservationAvailable = r.ReservationAvailable;
        e.OpeningHoursJson = CatalogWorkflow.TrimOrNull(r.OpeningHoursJson);
        e.AddressEn = CatalogWorkflow.TrimOrNull(r.AddressEn);
        e.AddressMy = CatalogWorkflow.TrimOrNull(r.AddressMy);
        e.Latitude = r.Latitude;
        e.Longitude = r.Longitude;
        e.Phone = CatalogWorkflow.TrimOrNull(r.Phone);
        e.Email = CatalogWorkflow.TrimOrNull(r.Email);
        e.Website = CatalogWorkflow.TrimOrNull(r.Website);
        e.CoverMediaId = r.CoverMediaId;
        e.GalleryMediaIds = CatalogWorkflow.CleanGuids(r.GalleryMediaIds);
    }
}
