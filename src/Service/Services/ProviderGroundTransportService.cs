using Idtp.Entity.Common;
using Idtp.Entity.Entities;
using Idtp.Entity.Enums;
using Idtp.Service.Common.Interfaces;
using Idtp.Service.Dtos;
using Idtp.Service.Dtos.Catalog;
using Idtp.Service.Interfaces.Repositories;
using Idtp.Service.Interfaces.Services;

namespace Idtp.Service.Services;

public sealed class ProviderGroundTransportService(
    IGroundTransportRepository transportRepository,
    IOrganizationAccessGuard accessGuard,
    IAuditService auditService,
    ICacheService cacheService,
    IUnitOfWork unitOfWork,
    IClock clock) : IProviderGroundTransportService
{
    public async Task<Result<IReadOnlyList<GroundTransportListingDto>>> ListAsync(Guid userId, Guid organizationId, CancellationToken ct = default)
    {
        var access = await accessGuard.AuthorizeAsync(userId, organizationId, StakeholderCategory.GroundTransport, cancellationToken: ct);
        if (access.IsFailure) return Result<IReadOnlyList<GroundTransportListingDto>>.Failure(access.Error!.Value);

        var items = await transportRepository.ListByOrganizationAsync(organizationId, ct);
        return Result<IReadOnlyList<GroundTransportListingDto>>.Success(items.Select(x => x.ToDto()).ToArray());
    }

    public async Task<Result<GroundTransportListingDto>> GetAsync(Guid userId, Guid organizationId, Guid id, CancellationToken ct = default)
    {
        var access = await accessGuard.AuthorizeAsync(userId, organizationId, StakeholderCategory.GroundTransport, cancellationToken: ct);
        if (access.IsFailure) return Result<GroundTransportListingDto>.Failure(access.Error!.Value);

        var entity = await transportRepository.GetByIdAsync(id, ct);
        return entity is null || entity.OrganizationId != organizationId
            ? Result<GroundTransportListingDto>.Failure(AppError.NotFound("transport_not_found", "Ground transport listing was not found."))
            : Result<GroundTransportListingDto>.Success(entity.ToDto());
    }

    public async Task<Result<GroundTransportListingDto>> CreateAsync(Guid userId, Guid organizationId, WriteGroundTransportListingRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var access = await accessGuard.AuthorizeAsync(userId, organizationId, StakeholderCategory.GroundTransport, OrganizationPermissions.CatalogEdit, cancellationToken: ct);
        if (access.IsFailure) return Result<GroundTransportListingDto>.Failure(access.Error!.Value);
        if (string.IsNullOrWhiteSpace(request.NameEn) || string.IsNullOrWhiteSpace(request.NameMy))
            return Result<GroundTransportListingDto>.Failure(AppError.Validation("missing_names", "Both name_en and name_my are required."));
        if (!request.RegionId.HasValue || request.RegionId.Value == Guid.Empty)
            return Result<GroundTransportListingDto>.Failure(AppError.Validation("region_required", "State / Region (region_id) is required."));
        if ((await transportRepository.ListByOrganizationAsync(organizationId, ct)).Count >= 1)
            return Result<GroundTransportListingDto>.Failure(AppError.Conflict("listing_limit_reached", "Currently each business account is limited to 1 primary listing."));

        var entity = new GroundTransportListing
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            Status = ListingStatus.Draft,
            NameEn = request.NameEn.Trim(),
            NameMy = request.NameMy.Trim(),
            CreatedAt = clock.UtcNow
        };

        ApplyFields(entity, request);
        transportRepository.Add(entity);
        await unitOfWork.SaveChangesAsync(ct);
        return Result<GroundTransportListingDto>.Success(entity.ToDto());
    }

    public async Task<Result<GroundTransportListingDto>> UpdateAsync(Guid userId, Guid organizationId, Guid id, WriteGroundTransportListingRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var access = await accessGuard.AuthorizeAsync(userId, organizationId, StakeholderCategory.GroundTransport, OrganizationPermissions.CatalogEdit, cancellationToken: ct);
        if (access.IsFailure) return Result<GroundTransportListingDto>.Failure(access.Error!.Value);
        if (string.IsNullOrWhiteSpace(request.NameEn) || string.IsNullOrWhiteSpace(request.NameMy))
            return Result<GroundTransportListingDto>.Failure(AppError.Validation("missing_names", "Both name_en and name_my are required."));
        if (!request.RegionId.HasValue || request.RegionId.Value == Guid.Empty)
            return Result<GroundTransportListingDto>.Failure(AppError.Validation("region_required", "State / Region (region_id) is required."));

        var entity = await transportRepository.GetByIdAsync(id, ct);
        if (entity is null || entity.OrganizationId != organizationId)
            return Result<GroundTransportListingDto>.Failure(AppError.NotFound("transport_not_found", "Ground transport listing was not found."));
        if (ConcurrencyGuard.Check(entity, request.ExpectedVersion) is { } conflict)
            return Result<GroundTransportListingDto>.Failure(conflict);

        entity.NameEn = request.NameEn.Trim();
        entity.NameMy = request.NameMy.Trim();
        ApplyFields(entity, request);
        transportRepository.Update(entity);
        await unitOfWork.SaveChangesAsync(ct);

        if (entity.Status == ListingStatus.Published)
        {
            await cacheService.BumpNamespaceVersionAsync(CacheNamespaces.Catalog, ct);
        }

        return Result<GroundTransportListingDto>.Success(entity.ToDto());
    }

    public async Task<Result<GroundTransportListingDto>> SubmitAsync(Guid userId, Guid organizationId, Guid id, CancellationToken ct = default)
    {
        var access = await accessGuard.AuthorizeAsync(userId, organizationId, StakeholderCategory.GroundTransport, OrganizationPermissions.CatalogSubmit, requireVerifiedOrganization: true, ct);
        if (access.IsFailure) return Result<GroundTransportListingDto>.Failure(access.Error!.Value);

        var entity = await transportRepository.GetByIdAsync(id, ct);
        if (entity is null || entity.OrganizationId != organizationId)
            return Result<GroundTransportListingDto>.Failure(AppError.NotFound("transport_not_found", "Ground transport listing was not found."));

        var transition = CatalogWorkflow.SubmitForReview(entity, clock.UtcNow);
        if (transition.IsFailure) return Result<GroundTransportListingDto>.Failure(transition.Error!.Value);

        transportRepository.Update(entity);
        auditService.Record(userId, "catalog.submitted", "GroundTransport", entity.Id.ToString("D"), details: new { entity.NameEn });
        await unitOfWork.SaveChangesAsync(ct);
        return Result<GroundTransportListingDto>.Success(entity.ToDto());
    }

    public async Task<Result<GroundTransportListingDto>> WithdrawAsync(Guid userId, Guid organizationId, Guid id, CancellationToken ct = default)
    {
        var access = await accessGuard.AuthorizeAsync(userId, organizationId, StakeholderCategory.GroundTransport, OrganizationPermissions.CatalogSubmit, cancellationToken: ct);
        if (access.IsFailure) return Result<GroundTransportListingDto>.Failure(access.Error!.Value);

        var entity = await transportRepository.GetByIdAsync(id, ct);
        if (entity is null || entity.OrganizationId != organizationId)
            return Result<GroundTransportListingDto>.Failure(AppError.NotFound("transport_not_found", "Ground transport listing was not found."));

        var wasPublished = entity.Status == ListingStatus.Published;
        var transition = CatalogWorkflow.WithdrawSubmission(entity);
        if (transition.IsFailure) return Result<GroundTransportListingDto>.Failure(transition.Error!.Value);

        transportRepository.Update(entity);
        auditService.Record(userId, "catalog.withdrawn", "GroundTransport", entity.Id.ToString("D"), details: new { entity.NameEn });
        await unitOfWork.SaveChangesAsync(ct);

        if (wasPublished)
        {
            await cacheService.BumpNamespaceVersionAsync(CacheNamespaces.Catalog, ct);
        }

        return Result<GroundTransportListingDto>.Success(entity.ToDto());
    }

    private static void ApplyFields(GroundTransportListing e, WriteGroundTransportListingRequest r)
    {
        e.RegionId = r.RegionId;
        e.TownshipId = r.TownshipId;
        e.DescriptionEn = CatalogWorkflow.TrimOrNull(r.DescriptionEn);
        e.DescriptionMy = CatalogWorkflow.TrimOrNull(r.DescriptionMy);
        e.TransportTypes = CatalogWorkflow.CleanStrings(r.TransportTypes);
        e.WithDriverAvailable = r.WithDriverAvailable;
        e.SelfDriveAvailable = r.SelfDriveAvailable;
        e.ServiceRegionIds = CatalogWorkflow.CleanGuids(r.ServiceRegionIds);
        e.FleetRatesJson = CatalogWorkflow.TrimOrNull(r.FleetRatesJson);
        e.StartingDailyRate = r.StartingDailyRate;
        e.Currency = string.IsNullOrWhiteSpace(r.Currency) ? "MMK" : r.Currency.Trim().ToUpperInvariant();
        e.AddressEn = CatalogWorkflow.TrimOrNull(r.AddressEn);
        e.AddressMy = CatalogWorkflow.TrimOrNull(r.AddressMy);
        e.Phone = CatalogWorkflow.TrimOrNull(r.Phone);
        e.Email = CatalogWorkflow.TrimOrNull(r.Email);
        e.Website = CatalogWorkflow.TrimOrNull(r.Website);
        e.CoverMediaId = r.CoverMediaId;
        e.GalleryMediaIds = CatalogWorkflow.CleanGuids(r.GalleryMediaIds);
    }
}
