using Idtp.Entity.Common;
using Idtp.Entity.Entities;
using Idtp.Entity.Enums;
using Idtp.Service.Common.Interfaces;
using Idtp.Service.Dtos;
using Idtp.Service.Dtos.Catalog;
using Idtp.Service.Interfaces.Repositories;
using Idtp.Service.Interfaces.Services;

namespace Idtp.Service.Services;

public sealed class ProviderNightlifeService(
    INightlifeRepository nightlifeRepository,
    IOrganizationAccessGuard accessGuard,
    IAuditService auditService,
    ICacheService cacheService,
    IUnitOfWork unitOfWork,
    IClock clock) : IProviderNightlifeService
{
    public async Task<Result<IReadOnlyList<NightlifeListingDto>>> ListAsync(Guid userId, Guid organizationId, CancellationToken ct = default)
    {
        var access = await accessGuard.AuthorizeAsync(userId, organizationId, StakeholderCategory.Nightlife, cancellationToken: ct);
        if (access.IsFailure) return Result<IReadOnlyList<NightlifeListingDto>>.Failure(access.Error!.Value);

        var items = await nightlifeRepository.ListByOrganizationAsync(organizationId, ct);
        return Result<IReadOnlyList<NightlifeListingDto>>.Success(items.Select(x => x.ToDto()).ToArray());
    }

    public async Task<Result<NightlifeListingDto>> GetAsync(Guid userId, Guid organizationId, Guid id, CancellationToken ct = default)
    {
        var access = await accessGuard.AuthorizeAsync(userId, organizationId, StakeholderCategory.Nightlife, cancellationToken: ct);
        if (access.IsFailure) return Result<NightlifeListingDto>.Failure(access.Error!.Value);

        var entity = await nightlifeRepository.GetByIdAsync(id, ct);
        return entity is null || entity.OrganizationId != organizationId
            ? Result<NightlifeListingDto>.Failure(AppError.NotFound("nightlife_not_found", "Nightlife listing was not found."))
            : Result<NightlifeListingDto>.Success(entity.ToDto());
    }

    public async Task<Result<NightlifeListingDto>> CreateAsync(Guid userId, Guid organizationId, WriteNightlifeListingRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var access = await accessGuard.AuthorizeAsync(userId, organizationId, StakeholderCategory.Nightlife, OrganizationPermissions.CatalogEdit, cancellationToken: ct);
        if (access.IsFailure) return Result<NightlifeListingDto>.Failure(access.Error!.Value);
        if (string.IsNullOrWhiteSpace(request.NameEn) || string.IsNullOrWhiteSpace(request.NameMy))
            return Result<NightlifeListingDto>.Failure(AppError.Validation("missing_names", "Both name_en and name_my are required."));
        if (!request.RegionId.HasValue || request.RegionId.Value == Guid.Empty)
            return Result<NightlifeListingDto>.Failure(AppError.Validation("region_required", "State / Region (region_id) is required."));
        if ((await nightlifeRepository.ListByOrganizationAsync(organizationId, ct)).Count >= 1)
            return Result<NightlifeListingDto>.Failure(AppError.Conflict("listing_limit_reached", "Currently each business account is limited to 1 primary listing."));

        var entity = new NightlifeListing
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            Status = ListingStatus.Draft,
            NameEn = request.NameEn.Trim(),
            NameMy = request.NameMy.Trim(),
            CreatedAt = clock.UtcNow
        };

        ApplyFields(entity, request);
        nightlifeRepository.Add(entity);
        await unitOfWork.SaveChangesAsync(ct);
        return Result<NightlifeListingDto>.Success(entity.ToDto());
    }

    public async Task<Result<NightlifeListingDto>> UpdateAsync(Guid userId, Guid organizationId, Guid id, WriteNightlifeListingRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var access = await accessGuard.AuthorizeAsync(userId, organizationId, StakeholderCategory.Nightlife, OrganizationPermissions.CatalogEdit, cancellationToken: ct);
        if (access.IsFailure) return Result<NightlifeListingDto>.Failure(access.Error!.Value);
        if (string.IsNullOrWhiteSpace(request.NameEn) || string.IsNullOrWhiteSpace(request.NameMy))
            return Result<NightlifeListingDto>.Failure(AppError.Validation("missing_names", "Both name_en and name_my are required."));
        if (!request.RegionId.HasValue || request.RegionId.Value == Guid.Empty)
            return Result<NightlifeListingDto>.Failure(AppError.Validation("region_required", "State / Region (region_id) is required."));

        var entity = await nightlifeRepository.GetByIdAsync(id, ct);
        if (entity is null || entity.OrganizationId != organizationId)
            return Result<NightlifeListingDto>.Failure(AppError.NotFound("nightlife_not_found", "Nightlife listing was not found."));
        if (ConcurrencyGuard.Check(entity, request.ExpectedVersion) is { } conflict)
            return Result<NightlifeListingDto>.Failure(conflict);

        entity.NameEn = request.NameEn.Trim();
        entity.NameMy = request.NameMy.Trim();
        ApplyFields(entity, request);
        nightlifeRepository.Update(entity);
        await unitOfWork.SaveChangesAsync(ct);

        if (entity.Status == ListingStatus.Published)
        {
            await cacheService.BumpNamespaceVersionAsync(CacheNamespaces.Catalog, ct);
        }

        return Result<NightlifeListingDto>.Success(entity.ToDto());
    }

    public async Task<Result<NightlifeListingDto>> SubmitAsync(Guid userId, Guid organizationId, Guid id, CancellationToken ct = default)
    {
        var access = await accessGuard.AuthorizeAsync(userId, organizationId, StakeholderCategory.Nightlife, OrganizationPermissions.CatalogSubmit, requireVerifiedOrganization: true, ct);
        if (access.IsFailure) return Result<NightlifeListingDto>.Failure(access.Error!.Value);

        var entity = await nightlifeRepository.GetByIdAsync(id, ct);
        if (entity is null || entity.OrganizationId != organizationId)
            return Result<NightlifeListingDto>.Failure(AppError.NotFound("nightlife_not_found", "Nightlife listing was not found."));

        var transition = CatalogWorkflow.SubmitForReview(entity, clock.UtcNow);
        if (transition.IsFailure) return Result<NightlifeListingDto>.Failure(transition.Error!.Value);

        nightlifeRepository.Update(entity);
        auditService.Record(userId, "catalog.submitted", "Nightlife", entity.Id.ToString("D"), details: new { entity.NameEn });
        await unitOfWork.SaveChangesAsync(ct);
        return Result<NightlifeListingDto>.Success(entity.ToDto());
    }

    public async Task<Result<NightlifeListingDto>> WithdrawAsync(Guid userId, Guid organizationId, Guid id, CancellationToken ct = default)
    {
        var access = await accessGuard.AuthorizeAsync(userId, organizationId, StakeholderCategory.Nightlife, OrganizationPermissions.CatalogSubmit, cancellationToken: ct);
        if (access.IsFailure) return Result<NightlifeListingDto>.Failure(access.Error!.Value);

        var entity = await nightlifeRepository.GetByIdAsync(id, ct);
        if (entity is null || entity.OrganizationId != organizationId)
            return Result<NightlifeListingDto>.Failure(AppError.NotFound("nightlife_not_found", "Nightlife listing was not found."));

        var wasPublished = entity.Status == ListingStatus.Published;
        var transition = CatalogWorkflow.WithdrawSubmission(entity);
        if (transition.IsFailure) return Result<NightlifeListingDto>.Failure(transition.Error!.Value);

        nightlifeRepository.Update(entity);
        auditService.Record(userId, "catalog.withdrawn", "Nightlife", entity.Id.ToString("D"), details: new { entity.NameEn });
        await unitOfWork.SaveChangesAsync(ct);

        if (wasPublished)
        {
            await cacheService.BumpNamespaceVersionAsync(CacheNamespaces.Catalog, ct);
        }

        return Result<NightlifeListingDto>.Success(entity.ToDto());
    }

    private static void ApplyFields(NightlifeListing e, WriteNightlifeListingRequest r)
    {
        e.RegionId = r.RegionId;
        e.TownshipId = r.TownshipId;
        e.DescriptionEn = CatalogWorkflow.TrimOrNull(r.DescriptionEn);
        e.DescriptionMy = CatalogWorkflow.TrimOrNull(r.DescriptionMy);
        e.VenueType = CatalogWorkflow.TrimOrNull(r.VenueType);
        e.Highlights = CatalogWorkflow.CleanStrings(r.Highlights);
        e.MinAge = r.MinAge;
        e.DressCode = CatalogWorkflow.TrimOrNull(r.DressCode);
        e.OpeningHoursJson = CatalogWorkflow.TrimOrNull(r.OpeningHoursJson);
        e.EntryFee = r.EntryFee;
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
