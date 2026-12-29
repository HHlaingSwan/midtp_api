using Idtp.Entity.Common;
using Idtp.Entity.Entities;
using Idtp.Entity.Enums;
using Idtp.Service.Common.Interfaces;
using Idtp.Service.Dtos;
using Idtp.Service.Dtos.Catalog;
using Idtp.Service.Interfaces.Repositories;
using Idtp.Service.Interfaces.Services;

namespace Idtp.Service.Services;

public sealed class ProviderWellnessService(
    IWellnessRepository wellnessRepository,
    IOrganizationAccessGuard accessGuard,
    IAuditService auditService,
    ICacheService cacheService,
    IUnitOfWork unitOfWork,
    IClock clock) : IProviderWellnessService
{
    public async Task<Result<IReadOnlyList<WellnessListingDto>>> ListAsync(Guid userId, Guid organizationId, CancellationToken ct = default)
    {
        var access = await accessGuard.AuthorizeAsync(userId, organizationId, StakeholderCategory.Wellness, cancellationToken: ct);
        if (access.IsFailure) return Result<IReadOnlyList<WellnessListingDto>>.Failure(access.Error!.Value);

        var items = await wellnessRepository.ListByOrganizationAsync(organizationId, ct);
        return Result<IReadOnlyList<WellnessListingDto>>.Success(items.Select(x => x.ToDto()).ToArray());
    }

    public async Task<Result<WellnessListingDto>> GetAsync(Guid userId, Guid organizationId, Guid id, CancellationToken ct = default)
    {
        var access = await accessGuard.AuthorizeAsync(userId, organizationId, StakeholderCategory.Wellness, cancellationToken: ct);
        if (access.IsFailure) return Result<WellnessListingDto>.Failure(access.Error!.Value);

        var entity = await wellnessRepository.GetByIdAsync(id, ct);
        return entity is null || entity.OrganizationId != organizationId
            ? Result<WellnessListingDto>.Failure(AppError.NotFound("wellness_not_found", "Wellness listing was not found."))
            : Result<WellnessListingDto>.Success(entity.ToDto());
    }

    public async Task<Result<WellnessListingDto>> CreateAsync(Guid userId, Guid organizationId, WriteWellnessListingRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var access = await accessGuard.AuthorizeAsync(userId, organizationId, StakeholderCategory.Wellness, OrganizationPermissions.CatalogEdit, cancellationToken: ct);
        if (access.IsFailure) return Result<WellnessListingDto>.Failure(access.Error!.Value);
        if (string.IsNullOrWhiteSpace(request.NameEn) || string.IsNullOrWhiteSpace(request.NameMy))
            return Result<WellnessListingDto>.Failure(AppError.Validation("missing_names", "Both name_en and name_my are required."));
        if (!request.RegionId.HasValue || request.RegionId.Value == Guid.Empty)
            return Result<WellnessListingDto>.Failure(AppError.Validation("region_required", "State / Region (region_id) is required."));
        if ((await wellnessRepository.ListByOrganizationAsync(organizationId, ct)).Count >= 1)
            return Result<WellnessListingDto>.Failure(AppError.Conflict("listing_limit_reached", "Currently each business account is limited to 1 primary listing."));

        var entity = new WellnessListing
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            Status = ListingStatus.Draft,
            NameEn = request.NameEn.Trim(),
            NameMy = request.NameMy.Trim(),
            CreatedAt = clock.UtcNow
        };

        ApplyFields(entity, request);
        wellnessRepository.Add(entity);
        await unitOfWork.SaveChangesAsync(ct);
        return Result<WellnessListingDto>.Success(entity.ToDto());
    }

    public async Task<Result<WellnessListingDto>> UpdateAsync(Guid userId, Guid organizationId, Guid id, WriteWellnessListingRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var access = await accessGuard.AuthorizeAsync(userId, organizationId, StakeholderCategory.Wellness, OrganizationPermissions.CatalogEdit, cancellationToken: ct);
        if (access.IsFailure) return Result<WellnessListingDto>.Failure(access.Error!.Value);
        if (string.IsNullOrWhiteSpace(request.NameEn) || string.IsNullOrWhiteSpace(request.NameMy))
            return Result<WellnessListingDto>.Failure(AppError.Validation("missing_names", "Both name_en and name_my are required."));
        if (!request.RegionId.HasValue || request.RegionId.Value == Guid.Empty)
            return Result<WellnessListingDto>.Failure(AppError.Validation("region_required", "State / Region (region_id) is required."));

        var entity = await wellnessRepository.GetByIdAsync(id, ct);
        if (entity is null || entity.OrganizationId != organizationId)
            return Result<WellnessListingDto>.Failure(AppError.NotFound("wellness_not_found", "Wellness listing was not found."));
        if (ConcurrencyGuard.Check(entity, request.ExpectedVersion) is { } conflict)
            return Result<WellnessListingDto>.Failure(conflict);

        entity.NameEn = request.NameEn.Trim();
        entity.NameMy = request.NameMy.Trim();
        ApplyFields(entity, request);
        wellnessRepository.Update(entity);
        await unitOfWork.SaveChangesAsync(ct);

        if (entity.Status == ListingStatus.Published)
        {
            await cacheService.BumpNamespaceVersionAsync(CacheNamespaces.Catalog, ct);
        }

        return Result<WellnessListingDto>.Success(entity.ToDto());
    }

    public async Task<Result<WellnessListingDto>> SubmitAsync(Guid userId, Guid organizationId, Guid id, CancellationToken ct = default)
    {
        var access = await accessGuard.AuthorizeAsync(userId, organizationId, StakeholderCategory.Wellness, OrganizationPermissions.CatalogSubmit, requireVerifiedOrganization: true, ct);
        if (access.IsFailure) return Result<WellnessListingDto>.Failure(access.Error!.Value);

        var entity = await wellnessRepository.GetByIdAsync(id, ct);
        if (entity is null || entity.OrganizationId != organizationId)
            return Result<WellnessListingDto>.Failure(AppError.NotFound("wellness_not_found", "Wellness listing was not found."));

        var transition = CatalogWorkflow.SubmitForReview(entity, clock.UtcNow);
        if (transition.IsFailure) return Result<WellnessListingDto>.Failure(transition.Error!.Value);

        wellnessRepository.Update(entity);
        auditService.Record(userId, "catalog.submitted", "Wellness", entity.Id.ToString("D"), details: new { entity.NameEn });
        await unitOfWork.SaveChangesAsync(ct);
        return Result<WellnessListingDto>.Success(entity.ToDto());
    }

    public async Task<Result<WellnessListingDto>> WithdrawAsync(Guid userId, Guid organizationId, Guid id, CancellationToken ct = default)
    {
        var access = await accessGuard.AuthorizeAsync(userId, organizationId, StakeholderCategory.Wellness, OrganizationPermissions.CatalogSubmit, cancellationToken: ct);
        if (access.IsFailure) return Result<WellnessListingDto>.Failure(access.Error!.Value);

        var entity = await wellnessRepository.GetByIdAsync(id, ct);
        if (entity is null || entity.OrganizationId != organizationId)
            return Result<WellnessListingDto>.Failure(AppError.NotFound("wellness_not_found", "Wellness listing was not found."));

        var wasPublished = entity.Status == ListingStatus.Published;
        var transition = CatalogWorkflow.WithdrawSubmission(entity);
        if (transition.IsFailure) return Result<WellnessListingDto>.Failure(transition.Error!.Value);

        wellnessRepository.Update(entity);
        auditService.Record(userId, "catalog.withdrawn", "Wellness", entity.Id.ToString("D"), details: new { entity.NameEn });
        await unitOfWork.SaveChangesAsync(ct);

        if (wasPublished)
        {
            await cacheService.BumpNamespaceVersionAsync(CacheNamespaces.Catalog, ct);
        }

        return Result<WellnessListingDto>.Success(entity.ToDto());
    }

    private static void ApplyFields(WellnessListing e, WriteWellnessListingRequest r)
    {
        e.RegionId = r.RegionId;
        e.TownshipId = r.TownshipId;
        e.DescriptionEn = CatalogWorkflow.TrimOrNull(r.DescriptionEn);
        e.DescriptionMy = CatalogWorkflow.TrimOrNull(r.DescriptionMy);
        e.WellnessCategory = CatalogWorkflow.TrimOrNull(r.WellnessCategory);
        e.Facilities = CatalogWorkflow.CleanStrings(r.Facilities);
        e.ServicesJson = CatalogWorkflow.TrimOrNull(r.ServicesJson);
        e.OpeningHoursJson = CatalogWorkflow.TrimOrNull(r.OpeningHoursJson);
        e.StartingPrice = r.StartingPrice;
        e.Currency = string.IsNullOrWhiteSpace(r.Currency) ? "MMK" : r.Currency.Trim().ToUpperInvariant();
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
