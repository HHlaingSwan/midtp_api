using Idtp.Entity.Common;
using Idtp.Entity.Entities;
using Idtp.Entity.Enums;
using Idtp.Service.Common.Interfaces;
using Idtp.Service.Dtos;
using Idtp.Service.Dtos.Catalog;
using Idtp.Service.Interfaces.Repositories;
using Idtp.Service.Interfaces.Services;

namespace Idtp.Service.Services;

public sealed class ProviderEventOrganizerService(
    IEventOrganizerRepository eventOrganizerRepository,
    IOrganizationAccessGuard accessGuard,
    IAuditService auditService,
    ICacheService cacheService,
    IUnitOfWork unitOfWork,
    IClock clock) : IProviderEventOrganizerService
{
    public async Task<Result<IReadOnlyList<EventOrganizerListingDto>>> ListAsync(Guid userId, Guid organizationId, CancellationToken ct = default)
    {
        var access = await accessGuard.AuthorizeAsync(userId, organizationId, StakeholderCategory.EventOrganizer, cancellationToken: ct);
        if (access.IsFailure) return Result<IReadOnlyList<EventOrganizerListingDto>>.Failure(access.Error!.Value);

        var items = await eventOrganizerRepository.ListByOrganizationAsync(organizationId, ct);
        return Result<IReadOnlyList<EventOrganizerListingDto>>.Success(items.Select(x => x.ToDto()).ToArray());
    }

    public async Task<Result<EventOrganizerListingDto>> GetAsync(Guid userId, Guid organizationId, Guid id, CancellationToken ct = default)
    {
        var access = await accessGuard.AuthorizeAsync(userId, organizationId, StakeholderCategory.EventOrganizer, cancellationToken: ct);
        if (access.IsFailure) return Result<EventOrganizerListingDto>.Failure(access.Error!.Value);

        var entity = await eventOrganizerRepository.GetByIdAsync(id, ct);
        return entity is null || entity.OrganizationId != organizationId
            ? Result<EventOrganizerListingDto>.Failure(AppError.NotFound("event_organizer_not_found", "Event organizer listing was not found."))
            : Result<EventOrganizerListingDto>.Success(entity.ToDto());
    }

    public async Task<Result<EventOrganizerListingDto>> CreateAsync(Guid userId, Guid organizationId, WriteEventOrganizerListingRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var access = await accessGuard.AuthorizeAsync(userId, organizationId, StakeholderCategory.EventOrganizer, OrganizationPermissions.CatalogEdit, cancellationToken: ct);
        if (access.IsFailure) return Result<EventOrganizerListingDto>.Failure(access.Error!.Value);
        if (string.IsNullOrWhiteSpace(request.NameEn) || string.IsNullOrWhiteSpace(request.NameMy))
            return Result<EventOrganizerListingDto>.Failure(AppError.Validation("missing_names", "Both name_en and name_my are required."));
        if (!request.RegionId.HasValue || request.RegionId.Value == Guid.Empty)
            return Result<EventOrganizerListingDto>.Failure(AppError.Validation("region_required", "State / Region (region_id) is required."));
        if ((await eventOrganizerRepository.ListByOrganizationAsync(organizationId, ct)).Count >= 1)
            return Result<EventOrganizerListingDto>.Failure(AppError.Conflict("listing_limit_reached", "Currently each business account is limited to 1 primary listing."));

        var entity = new EventOrganizerListing
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            Status = ListingStatus.Draft,
            NameEn = request.NameEn.Trim(),
            NameMy = request.NameMy.Trim(),
            CreatedAt = clock.UtcNow
        };

        ApplyFields(entity, request);
        eventOrganizerRepository.Add(entity);
        await unitOfWork.SaveChangesAsync(ct);
        return Result<EventOrganizerListingDto>.Success(entity.ToDto());
    }

    public async Task<Result<EventOrganizerListingDto>> UpdateAsync(Guid userId, Guid organizationId, Guid id, WriteEventOrganizerListingRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var access = await accessGuard.AuthorizeAsync(userId, organizationId, StakeholderCategory.EventOrganizer, OrganizationPermissions.CatalogEdit, cancellationToken: ct);
        if (access.IsFailure) return Result<EventOrganizerListingDto>.Failure(access.Error!.Value);
        if (string.IsNullOrWhiteSpace(request.NameEn) || string.IsNullOrWhiteSpace(request.NameMy))
            return Result<EventOrganizerListingDto>.Failure(AppError.Validation("missing_names", "Both name_en and name_my are required."));
        if (!request.RegionId.HasValue || request.RegionId.Value == Guid.Empty)
            return Result<EventOrganizerListingDto>.Failure(AppError.Validation("region_required", "State / Region (region_id) is required."));

        var entity = await eventOrganizerRepository.GetByIdAsync(id, ct);
        if (entity is null || entity.OrganizationId != organizationId)
            return Result<EventOrganizerListingDto>.Failure(AppError.NotFound("event_organizer_not_found", "Event organizer listing was not found."));
        if (ConcurrencyGuard.Check(entity, request.ExpectedVersion) is { } conflict)
            return Result<EventOrganizerListingDto>.Failure(conflict);

        entity.NameEn = request.NameEn.Trim();
        entity.NameMy = request.NameMy.Trim();
        ApplyFields(entity, request);
        eventOrganizerRepository.Update(entity);
        await unitOfWork.SaveChangesAsync(ct);

        if (entity.Status == ListingStatus.Published)
        {
            await cacheService.BumpNamespaceVersionAsync(CacheNamespaces.Catalog, ct);
        }

        return Result<EventOrganizerListingDto>.Success(entity.ToDto());
    }

    public async Task<Result<EventOrganizerListingDto>> SubmitAsync(Guid userId, Guid organizationId, Guid id, CancellationToken ct = default)
    {
        var access = await accessGuard.AuthorizeAsync(userId, organizationId, StakeholderCategory.EventOrganizer, OrganizationPermissions.CatalogSubmit, requireVerifiedOrganization: true, ct);
        if (access.IsFailure) return Result<EventOrganizerListingDto>.Failure(access.Error!.Value);

        var entity = await eventOrganizerRepository.GetByIdAsync(id, ct);
        if (entity is null || entity.OrganizationId != organizationId)
            return Result<EventOrganizerListingDto>.Failure(AppError.NotFound("event_organizer_not_found", "Event organizer listing was not found."));

        var transition = CatalogWorkflow.SubmitForReview(entity, clock.UtcNow);
        if (transition.IsFailure) return Result<EventOrganizerListingDto>.Failure(transition.Error!.Value);

        eventOrganizerRepository.Update(entity);
        auditService.Record(userId, "catalog.submitted", "EventOrganizer", entity.Id.ToString("D"), details: new { entity.NameEn });
        await unitOfWork.SaveChangesAsync(ct);
        return Result<EventOrganizerListingDto>.Success(entity.ToDto());
    }

    public async Task<Result<EventOrganizerListingDto>> WithdrawAsync(Guid userId, Guid organizationId, Guid id, CancellationToken ct = default)
    {
        var access = await accessGuard.AuthorizeAsync(userId, organizationId, StakeholderCategory.EventOrganizer, OrganizationPermissions.CatalogSubmit, cancellationToken: ct);
        if (access.IsFailure) return Result<EventOrganizerListingDto>.Failure(access.Error!.Value);

        var entity = await eventOrganizerRepository.GetByIdAsync(id, ct);
        if (entity is null || entity.OrganizationId != organizationId)
            return Result<EventOrganizerListingDto>.Failure(AppError.NotFound("event_organizer_not_found", "Event organizer listing was not found."));

        var wasPublished = entity.Status == ListingStatus.Published;
        var transition = CatalogWorkflow.WithdrawSubmission(entity);
        if (transition.IsFailure) return Result<EventOrganizerListingDto>.Failure(transition.Error!.Value);

        eventOrganizerRepository.Update(entity);
        auditService.Record(userId, "catalog.withdrawn", "EventOrganizer", entity.Id.ToString("D"), details: new { entity.NameEn });
        await unitOfWork.SaveChangesAsync(ct);

        if (wasPublished)
        {
            await cacheService.BumpNamespaceVersionAsync(CacheNamespaces.Catalog, ct);
        }

        return Result<EventOrganizerListingDto>.Success(entity.ToDto());
    }

    private static void ApplyFields(EventOrganizerListing e, WriteEventOrganizerListingRequest r)
    {
        e.RegionId = r.RegionId;
        e.TownshipId = r.TownshipId;
        e.DescriptionEn = CatalogWorkflow.TrimOrNull(r.DescriptionEn);
        e.DescriptionMy = CatalogWorkflow.TrimOrNull(r.DescriptionMy);
        e.EventTypes = CatalogWorkflow.CleanStrings(r.EventTypes);
        e.MaxAttendeeCapacity = r.MaxAttendeeCapacity;
        e.ServiceRegionIds = CatalogWorkflow.CleanGuids(r.ServiceRegionIds);
        e.PackagesJson = CatalogWorkflow.TrimOrNull(r.PackagesJson);
        e.AddressEn = CatalogWorkflow.TrimOrNull(r.AddressEn);
        e.AddressMy = CatalogWorkflow.TrimOrNull(r.AddressMy);
        e.Phone = CatalogWorkflow.TrimOrNull(r.Phone);
        e.Email = CatalogWorkflow.TrimOrNull(r.Email);
        e.Website = CatalogWorkflow.TrimOrNull(r.Website);
        e.CoverMediaId = r.CoverMediaId;
        e.GalleryMediaIds = CatalogWorkflow.CleanGuids(r.GalleryMediaIds);
    }
}
