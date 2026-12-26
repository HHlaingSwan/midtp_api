using Idtp.Entity.Common;
using Idtp.Entity.Entities;
using Idtp.Entity.Enums;
using Idtp.Service.Common.Interfaces;
using Idtp.Service.Dtos;
using Idtp.Service.Dtos.Catalog;
using Idtp.Service.Interfaces.Repositories;
using Idtp.Service.Interfaces.Services;

namespace Idtp.Service.Services;

public sealed class ProviderSpecialtyCatalogService(
    ISpecialtyCatalogRepository repository,
    IOrganizationAccessGuard accessGuard,
    IUnitOfWork unitOfWork,
    IClock clock) : IProviderSpecialtyCatalogService
{
    // ---- Dining (Category: Dining) ----

    public async Task<Result<IReadOnlyList<DiningListingDto>>> ListDiningAsync(Guid userId, Guid organizationId, CancellationToken ct = default)
    {
        var access = await accessGuard.AuthorizeAsync(userId, organizationId, StakeholderCategory.Dining, cancellationToken: ct);
        if (access.IsFailure) return Result<IReadOnlyList<DiningListingDto>>.Failure(access.Error!.Value);

        var items = await repository.ListDiningByOrgAsync(organizationId, ct);
        return Result<IReadOnlyList<DiningListingDto>>.Success(items.Select(x => x.ToDto()).ToArray());
    }

    public async Task<Result<DiningListingDto>> CreateDiningAsync(Guid userId, Guid organizationId, WriteDiningListingRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var access = await accessGuard.AuthorizeAsync(userId, organizationId, StakeholderCategory.Dining, OrganizationPermissions.CatalogEdit, cancellationToken: ct);
        if (access.IsFailure) return Result<DiningListingDto>.Failure(access.Error!.Value);
        if (MissingNames(request.NameEn, request.NameMy) is { } err) return Result<DiningListingDto>.Failure(err);

        var entity = new DiningListing
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            Status = ListingStatus.Draft,
            NameEn = request.NameEn.Trim(),
            NameMy = request.NameMy.Trim(),
            CreatedAt = clock.UtcNow
        };
        ApplyDining(entity, request);
        repository.AddDining(entity);
        await unitOfWork.SaveChangesAsync(ct);
        return Result<DiningListingDto>.Success(entity.ToDto());
    }

    public async Task<Result<DiningListingDto>> UpdateDiningAsync(Guid userId, Guid organizationId, Guid id, WriteDiningListingRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var access = await accessGuard.AuthorizeAsync(userId, organizationId, StakeholderCategory.Dining, OrganizationPermissions.CatalogEdit, cancellationToken: ct);
        if (access.IsFailure) return Result<DiningListingDto>.Failure(access.Error!.Value);
        if (MissingNames(request.NameEn, request.NameMy) is { } err) return Result<DiningListingDto>.Failure(err);

        var entity = await repository.GetDiningByIdAsync(id, ct);
        if (entity is null || entity.OrganizationId != organizationId)
            return Result<DiningListingDto>.Failure(AppError.NotFound("dining_not_found", "Dining listing was not found."));
        if (ConcurrencyGuard.Check(entity, request.ExpectedVersion) is { } conflict)
            return Result<DiningListingDto>.Failure(conflict);

        entity.NameEn = request.NameEn.Trim();
        entity.NameMy = request.NameMy.Trim();
        ApplyDining(entity, request);
        repository.UpdateDining(entity);
        await unitOfWork.SaveChangesAsync(ct);
        return Result<DiningListingDto>.Success(entity.ToDto());
    }

    public async Task<Result<DiningListingDto>> SubmitDiningAsync(Guid userId, Guid organizationId, Guid id, CancellationToken ct = default)
    {
        var access = await accessGuard.AuthorizeAsync(userId, organizationId, StakeholderCategory.Dining, OrganizationPermissions.CatalogSubmit, requireVerifiedOrganization: true, ct);
        if (access.IsFailure) return Result<DiningListingDto>.Failure(access.Error!.Value);

        var entity = await repository.GetDiningByIdAsync(id, ct);
        if (entity is null || entity.OrganizationId != organizationId)
            return Result<DiningListingDto>.Failure(AppError.NotFound("dining_not_found", "Dining listing was not found."));

        var transition = CatalogWorkflow.SubmitForReview(entity, clock.UtcNow);
        if (transition.IsFailure) return Result<DiningListingDto>.Failure(transition.Error!.Value);

        repository.UpdateDining(entity);
        await unitOfWork.SaveChangesAsync(ct);
        return Result<DiningListingDto>.Success(entity.ToDto());
    }

    // ---- Wellness (Category: Wellness) ----

    public async Task<Result<IReadOnlyList<WellnessListingDto>>> ListWellnessAsync(Guid userId, Guid organizationId, CancellationToken ct = default)
    {
        var access = await accessGuard.AuthorizeAsync(userId, organizationId, StakeholderCategory.Wellness, cancellationToken: ct);
        if (access.IsFailure) return Result<IReadOnlyList<WellnessListingDto>>.Failure(access.Error!.Value);

        var items = await repository.ListWellnessByOrgAsync(organizationId, ct);
        return Result<IReadOnlyList<WellnessListingDto>>.Success(items.Select(x => x.ToDto()).ToArray());
    }

    public async Task<Result<WellnessListingDto>> CreateWellnessAsync(Guid userId, Guid organizationId, WriteWellnessListingRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var access = await accessGuard.AuthorizeAsync(userId, organizationId, StakeholderCategory.Wellness, OrganizationPermissions.CatalogEdit, cancellationToken: ct);
        if (access.IsFailure) return Result<WellnessListingDto>.Failure(access.Error!.Value);
        if (MissingNames(request.NameEn, request.NameMy) is { } err) return Result<WellnessListingDto>.Failure(err);

        var entity = new WellnessListing
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            Status = ListingStatus.Draft,
            NameEn = request.NameEn.Trim(),
            NameMy = request.NameMy.Trim(),
            CreatedAt = clock.UtcNow
        };
        ApplyWellness(entity, request);
        repository.AddWellness(entity);
        await unitOfWork.SaveChangesAsync(ct);
        return Result<WellnessListingDto>.Success(entity.ToDto());
    }

    public async Task<Result<WellnessListingDto>> UpdateWellnessAsync(Guid userId, Guid organizationId, Guid id, WriteWellnessListingRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var access = await accessGuard.AuthorizeAsync(userId, organizationId, StakeholderCategory.Wellness, OrganizationPermissions.CatalogEdit, cancellationToken: ct);
        if (access.IsFailure) return Result<WellnessListingDto>.Failure(access.Error!.Value);
        if (MissingNames(request.NameEn, request.NameMy) is { } err) return Result<WellnessListingDto>.Failure(err);

        var entity = await repository.GetWellnessByIdAsync(id, ct);
        if (entity is null || entity.OrganizationId != organizationId)
            return Result<WellnessListingDto>.Failure(AppError.NotFound("wellness_not_found", "Wellness listing was not found."));
        if (ConcurrencyGuard.Check(entity, request.ExpectedVersion) is { } conflict)
            return Result<WellnessListingDto>.Failure(conflict);

        entity.NameEn = request.NameEn.Trim();
        entity.NameMy = request.NameMy.Trim();
        ApplyWellness(entity, request);
        repository.UpdateWellness(entity);
        await unitOfWork.SaveChangesAsync(ct);
        return Result<WellnessListingDto>.Success(entity.ToDto());
    }

    public async Task<Result<WellnessListingDto>> SubmitWellnessAsync(Guid userId, Guid organizationId, Guid id, CancellationToken ct = default)
    {
        var access = await accessGuard.AuthorizeAsync(userId, organizationId, StakeholderCategory.Wellness, OrganizationPermissions.CatalogSubmit, requireVerifiedOrganization: true, ct);
        if (access.IsFailure) return Result<WellnessListingDto>.Failure(access.Error!.Value);

        var entity = await repository.GetWellnessByIdAsync(id, ct);
        if (entity is null || entity.OrganizationId != organizationId)
            return Result<WellnessListingDto>.Failure(AppError.NotFound("wellness_not_found", "Wellness listing was not found."));

        var transition = CatalogWorkflow.SubmitForReview(entity, clock.UtcNow);
        if (transition.IsFailure) return Result<WellnessListingDto>.Failure(transition.Error!.Value);

        repository.UpdateWellness(entity);
        await unitOfWork.SaveChangesAsync(ct);
        return Result<WellnessListingDto>.Success(entity.ToDto());
    }

    // ---- Nightlife (Category: Nightlife) ----

    public async Task<Result<IReadOnlyList<NightlifeListingDto>>> ListNightlifeAsync(Guid userId, Guid organizationId, CancellationToken ct = default)
    {
        var access = await accessGuard.AuthorizeAsync(userId, organizationId, StakeholderCategory.Nightlife, cancellationToken: ct);
        if (access.IsFailure) return Result<IReadOnlyList<NightlifeListingDto>>.Failure(access.Error!.Value);

        var items = await repository.ListNightlifeByOrgAsync(organizationId, ct);
        return Result<IReadOnlyList<NightlifeListingDto>>.Success(items.Select(x => x.ToDto()).ToArray());
    }

    public async Task<Result<NightlifeListingDto>> CreateNightlifeAsync(Guid userId, Guid organizationId, WriteNightlifeListingRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var access = await accessGuard.AuthorizeAsync(userId, organizationId, StakeholderCategory.Nightlife, OrganizationPermissions.CatalogEdit, cancellationToken: ct);
        if (access.IsFailure) return Result<NightlifeListingDto>.Failure(access.Error!.Value);
        if (MissingNames(request.NameEn, request.NameMy) is { } err) return Result<NightlifeListingDto>.Failure(err);

        var entity = new NightlifeListing
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            Status = ListingStatus.Draft,
            NameEn = request.NameEn.Trim(),
            NameMy = request.NameMy.Trim(),
            CreatedAt = clock.UtcNow
        };
        ApplyNightlife(entity, request);
        repository.AddNightlife(entity);
        await unitOfWork.SaveChangesAsync(ct);
        return Result<NightlifeListingDto>.Success(entity.ToDto());
    }

    public async Task<Result<NightlifeListingDto>> UpdateNightlifeAsync(Guid userId, Guid organizationId, Guid id, WriteNightlifeListingRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var access = await accessGuard.AuthorizeAsync(userId, organizationId, StakeholderCategory.Nightlife, OrganizationPermissions.CatalogEdit, cancellationToken: ct);
        if (access.IsFailure) return Result<NightlifeListingDto>.Failure(access.Error!.Value);
        if (MissingNames(request.NameEn, request.NameMy) is { } err) return Result<NightlifeListingDto>.Failure(err);

        var entity = await repository.GetNightlifeByIdAsync(id, ct);
        if (entity is null || entity.OrganizationId != organizationId)
            return Result<NightlifeListingDto>.Failure(AppError.NotFound("nightlife_not_found", "Nightlife listing was not found."));
        if (ConcurrencyGuard.Check(entity, request.ExpectedVersion) is { } conflict)
            return Result<NightlifeListingDto>.Failure(conflict);

        entity.NameEn = request.NameEn.Trim();
        entity.NameMy = request.NameMy.Trim();
        ApplyNightlife(entity, request);
        repository.UpdateNightlife(entity);
        await unitOfWork.SaveChangesAsync(ct);
        return Result<NightlifeListingDto>.Success(entity.ToDto());
    }

    public async Task<Result<NightlifeListingDto>> SubmitNightlifeAsync(Guid userId, Guid organizationId, Guid id, CancellationToken ct = default)
    {
        var access = await accessGuard.AuthorizeAsync(userId, organizationId, StakeholderCategory.Nightlife, OrganizationPermissions.CatalogSubmit, requireVerifiedOrganization: true, ct);
        if (access.IsFailure) return Result<NightlifeListingDto>.Failure(access.Error!.Value);

        var entity = await repository.GetNightlifeByIdAsync(id, ct);
        if (entity is null || entity.OrganizationId != organizationId)
            return Result<NightlifeListingDto>.Failure(AppError.NotFound("nightlife_not_found", "Nightlife listing was not found."));

        var transition = CatalogWorkflow.SubmitForReview(entity, clock.UtcNow);
        if (transition.IsFailure) return Result<NightlifeListingDto>.Failure(transition.Error!.Value);

        repository.UpdateNightlife(entity);
        await unitOfWork.SaveChangesAsync(ct);
        return Result<NightlifeListingDto>.Success(entity.ToDto());
    }

    // ---- GroundTransport (Category: GroundTransport) ----

    public async Task<Result<IReadOnlyList<GroundTransportListingDto>>> ListGroundTransportAsync(Guid userId, Guid organizationId, CancellationToken ct = default)
    {
        var access = await accessGuard.AuthorizeAsync(userId, organizationId, StakeholderCategory.GroundTransport, cancellationToken: ct);
        if (access.IsFailure) return Result<IReadOnlyList<GroundTransportListingDto>>.Failure(access.Error!.Value);

        var items = await repository.ListGroundTransportByOrgAsync(organizationId, ct);
        return Result<IReadOnlyList<GroundTransportListingDto>>.Success(items.Select(x => x.ToDto()).ToArray());
    }

    public async Task<Result<GroundTransportListingDto>> CreateGroundTransportAsync(Guid userId, Guid organizationId, WriteGroundTransportListingRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var access = await accessGuard.AuthorizeAsync(userId, organizationId, StakeholderCategory.GroundTransport, OrganizationPermissions.CatalogEdit, cancellationToken: ct);
        if (access.IsFailure) return Result<GroundTransportListingDto>.Failure(access.Error!.Value);
        if (MissingNames(request.NameEn, request.NameMy) is { } err) return Result<GroundTransportListingDto>.Failure(err);

        var entity = new GroundTransportListing
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            Status = ListingStatus.Draft,
            NameEn = request.NameEn.Trim(),
            NameMy = request.NameMy.Trim(),
            CreatedAt = clock.UtcNow
        };
        ApplyGroundTransport(entity, request);
        repository.AddGroundTransport(entity);
        await unitOfWork.SaveChangesAsync(ct);
        return Result<GroundTransportListingDto>.Success(entity.ToDto());
    }

    public async Task<Result<GroundTransportListingDto>> UpdateGroundTransportAsync(Guid userId, Guid organizationId, Guid id, WriteGroundTransportListingRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var access = await accessGuard.AuthorizeAsync(userId, organizationId, StakeholderCategory.GroundTransport, OrganizationPermissions.CatalogEdit, cancellationToken: ct);
        if (access.IsFailure) return Result<GroundTransportListingDto>.Failure(access.Error!.Value);
        if (MissingNames(request.NameEn, request.NameMy) is { } err) return Result<GroundTransportListingDto>.Failure(err);

        var entity = await repository.GetGroundTransportByIdAsync(id, ct);
        if (entity is null || entity.OrganizationId != organizationId)
            return Result<GroundTransportListingDto>.Failure(AppError.NotFound("transport_not_found", "Ground transport listing was not found."));
        if (ConcurrencyGuard.Check(entity, request.ExpectedVersion) is { } conflict)
            return Result<GroundTransportListingDto>.Failure(conflict);

        entity.NameEn = request.NameEn.Trim();
        entity.NameMy = request.NameMy.Trim();
        ApplyGroundTransport(entity, request);
        repository.UpdateGroundTransport(entity);
        await unitOfWork.SaveChangesAsync(ct);
        return Result<GroundTransportListingDto>.Success(entity.ToDto());
    }

    public async Task<Result<GroundTransportListingDto>> SubmitGroundTransportAsync(Guid userId, Guid organizationId, Guid id, CancellationToken ct = default)
    {
        var access = await accessGuard.AuthorizeAsync(userId, organizationId, StakeholderCategory.GroundTransport, OrganizationPermissions.CatalogSubmit, requireVerifiedOrganization: true, ct);
        if (access.IsFailure) return Result<GroundTransportListingDto>.Failure(access.Error!.Value);

        var entity = await repository.GetGroundTransportByIdAsync(id, ct);
        if (entity is null || entity.OrganizationId != organizationId)
            return Result<GroundTransportListingDto>.Failure(AppError.NotFound("transport_not_found", "Ground transport listing was not found."));

        var transition = CatalogWorkflow.SubmitForReview(entity, clock.UtcNow);
        if (transition.IsFailure) return Result<GroundTransportListingDto>.Failure(transition.Error!.Value);

        repository.UpdateGroundTransport(entity);
        await unitOfWork.SaveChangesAsync(ct);
        return Result<GroundTransportListingDto>.Success(entity.ToDto());
    }

    // ---- Retail (Category: Retail) ----

    public async Task<Result<IReadOnlyList<RetailListingDto>>> ListRetailAsync(Guid userId, Guid organizationId, CancellationToken ct = default)
    {
        var access = await accessGuard.AuthorizeAsync(userId, organizationId, StakeholderCategory.Retail, cancellationToken: ct);
        if (access.IsFailure) return Result<IReadOnlyList<RetailListingDto>>.Failure(access.Error!.Value);

        var items = await repository.ListRetailByOrgAsync(organizationId, ct);
        return Result<IReadOnlyList<RetailListingDto>>.Success(items.Select(x => x.ToDto()).ToArray());
    }

    public async Task<Result<RetailListingDto>> CreateRetailAsync(Guid userId, Guid organizationId, WriteRetailListingRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var access = await accessGuard.AuthorizeAsync(userId, organizationId, StakeholderCategory.Retail, OrganizationPermissions.CatalogEdit, cancellationToken: ct);
        if (access.IsFailure) return Result<RetailListingDto>.Failure(access.Error!.Value);
        if (MissingNames(request.NameEn, request.NameMy) is { } err) return Result<RetailListingDto>.Failure(err);

        var entity = new RetailListing
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            Status = ListingStatus.Draft,
            NameEn = request.NameEn.Trim(),
            NameMy = request.NameMy.Trim(),
            CreatedAt = clock.UtcNow
        };
        ApplyRetail(entity, request);
        repository.AddRetail(entity);
        await unitOfWork.SaveChangesAsync(ct);
        return Result<RetailListingDto>.Success(entity.ToDto());
    }

    public async Task<Result<RetailListingDto>> UpdateRetailAsync(Guid userId, Guid organizationId, Guid id, WriteRetailListingRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var access = await accessGuard.AuthorizeAsync(userId, organizationId, StakeholderCategory.Retail, OrganizationPermissions.CatalogEdit, cancellationToken: ct);
        if (access.IsFailure) return Result<RetailListingDto>.Failure(access.Error!.Value);
        if (MissingNames(request.NameEn, request.NameMy) is { } err) return Result<RetailListingDto>.Failure(err);

        var entity = await repository.GetRetailByIdAsync(id, ct);
        if (entity is null || entity.OrganizationId != organizationId)
            return Result<RetailListingDto>.Failure(AppError.NotFound("retail_not_found", "Retail listing was not found."));
        if (ConcurrencyGuard.Check(entity, request.ExpectedVersion) is { } conflict)
            return Result<RetailListingDto>.Failure(conflict);

        entity.NameEn = request.NameEn.Trim();
        entity.NameMy = request.NameMy.Trim();
        ApplyRetail(entity, request);
        repository.UpdateRetail(entity);
        await unitOfWork.SaveChangesAsync(ct);
        return Result<RetailListingDto>.Success(entity.ToDto());
    }

    public async Task<Result<RetailListingDto>> SubmitRetailAsync(Guid userId, Guid organizationId, Guid id, CancellationToken ct = default)
    {
        var access = await accessGuard.AuthorizeAsync(userId, organizationId, StakeholderCategory.Retail, OrganizationPermissions.CatalogSubmit, requireVerifiedOrganization: true, ct);
        if (access.IsFailure) return Result<RetailListingDto>.Failure(access.Error!.Value);

        var entity = await repository.GetRetailByIdAsync(id, ct);
        if (entity is null || entity.OrganizationId != organizationId)
            return Result<RetailListingDto>.Failure(AppError.NotFound("retail_not_found", "Retail listing was not found."));

        var transition = CatalogWorkflow.SubmitForReview(entity, clock.UtcNow);
        if (transition.IsFailure) return Result<RetailListingDto>.Failure(transition.Error!.Value);

        repository.UpdateRetail(entity);
        await unitOfWork.SaveChangesAsync(ct);
        return Result<RetailListingDto>.Success(entity.ToDto());
    }

    // ---- EventOrganizer (Category: EventOrganizer) ----

    public async Task<Result<IReadOnlyList<EventOrganizerListingDto>>> ListEventOrganizersAsync(Guid userId, Guid organizationId, CancellationToken ct = default)
    {
        var access = await accessGuard.AuthorizeAsync(userId, organizationId, StakeholderCategory.EventOrganizer, cancellationToken: ct);
        if (access.IsFailure) return Result<IReadOnlyList<EventOrganizerListingDto>>.Failure(access.Error!.Value);

        var items = await repository.ListEventOrganizerByOrgAsync(organizationId, ct);
        return Result<IReadOnlyList<EventOrganizerListingDto>>.Success(items.Select(x => x.ToDto()).ToArray());
    }

    public async Task<Result<EventOrganizerListingDto>> CreateEventOrganizerAsync(Guid userId, Guid organizationId, WriteEventOrganizerListingRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var access = await accessGuard.AuthorizeAsync(userId, organizationId, StakeholderCategory.EventOrganizer, OrganizationPermissions.CatalogEdit, cancellationToken: ct);
        if (access.IsFailure) return Result<EventOrganizerListingDto>.Failure(access.Error!.Value);
        if (MissingNames(request.NameEn, request.NameMy) is { } err) return Result<EventOrganizerListingDto>.Failure(err);

        var entity = new EventOrganizerListing
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            Status = ListingStatus.Draft,
            NameEn = request.NameEn.Trim(),
            NameMy = request.NameMy.Trim(),
            CreatedAt = clock.UtcNow
        };
        ApplyEventOrganizer(entity, request);
        repository.AddEventOrganizer(entity);
        await unitOfWork.SaveChangesAsync(ct);
        return Result<EventOrganizerListingDto>.Success(entity.ToDto());
    }

    public async Task<Result<EventOrganizerListingDto>> UpdateEventOrganizerAsync(Guid userId, Guid organizationId, Guid id, WriteEventOrganizerListingRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var access = await accessGuard.AuthorizeAsync(userId, organizationId, StakeholderCategory.EventOrganizer, OrganizationPermissions.CatalogEdit, cancellationToken: ct);
        if (access.IsFailure) return Result<EventOrganizerListingDto>.Failure(access.Error!.Value);
        if (MissingNames(request.NameEn, request.NameMy) is { } err) return Result<EventOrganizerListingDto>.Failure(err);

        var entity = await repository.GetEventOrganizerByIdAsync(id, ct);
        if (entity is null || entity.OrganizationId != organizationId)
            return Result<EventOrganizerListingDto>.Failure(AppError.NotFound("event_organizer_not_found", "Event organizer listing was not found."));
        if (ConcurrencyGuard.Check(entity, request.ExpectedVersion) is { } conflict)
            return Result<EventOrganizerListingDto>.Failure(conflict);

        entity.NameEn = request.NameEn.Trim();
        entity.NameMy = request.NameMy.Trim();
        ApplyEventOrganizer(entity, request);
        repository.UpdateEventOrganizer(entity);
        await unitOfWork.SaveChangesAsync(ct);
        return Result<EventOrganizerListingDto>.Success(entity.ToDto());
    }

    public async Task<Result<EventOrganizerListingDto>> SubmitEventOrganizerAsync(Guid userId, Guid organizationId, Guid id, CancellationToken ct = default)
    {
        var access = await accessGuard.AuthorizeAsync(userId, organizationId, StakeholderCategory.EventOrganizer, OrganizationPermissions.CatalogSubmit, requireVerifiedOrganization: true, ct);
        if (access.IsFailure) return Result<EventOrganizerListingDto>.Failure(access.Error!.Value);

        var entity = await repository.GetEventOrganizerByIdAsync(id, ct);
        if (entity is null || entity.OrganizationId != organizationId)
            return Result<EventOrganizerListingDto>.Failure(AppError.NotFound("event_organizer_not_found", "Event organizer listing was not found."));

        var transition = CatalogWorkflow.SubmitForReview(entity, clock.UtcNow);
        if (transition.IsFailure) return Result<EventOrganizerListingDto>.Failure(transition.Error!.Value);

        repository.UpdateEventOrganizer(entity);
        await unitOfWork.SaveChangesAsync(ct);
        return Result<EventOrganizerListingDto>.Success(entity.ToDto());
    }

    private static AppError? MissingNames(string? nameEn, string? nameMy) =>
        string.IsNullOrWhiteSpace(nameEn) || string.IsNullOrWhiteSpace(nameMy)
            ? AppError.Validation("missing_names", "Both name_en and name_my are required.")
            : null;

    private static void ApplyDining(DiningListing e, WriteDiningListingRequest r)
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

    private static void ApplyWellness(WellnessListing e, WriteWellnessListingRequest r)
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

    private static void ApplyNightlife(NightlifeListing e, WriteNightlifeListingRequest r)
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

    private static void ApplyGroundTransport(GroundTransportListing e, WriteGroundTransportListingRequest r)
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

    private static void ApplyRetail(RetailListing e, WriteRetailListingRequest r)
    {
        e.RegionId = r.RegionId;
        e.TownshipId = r.TownshipId;
        e.DescriptionEn = CatalogWorkflow.TrimOrNull(r.DescriptionEn);
        e.DescriptionMy = CatalogWorkflow.TrimOrNull(r.DescriptionMy);
        e.ProductCategories = CatalogWorkflow.CleanStrings(r.ProductCategories);
        e.LocalArtisanVerified = r.LocalArtisanVerified;
        e.PaymentMethods = CatalogWorkflow.CleanStrings(r.PaymentMethods);
        e.InternationalShipping = r.InternationalShipping;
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

    private static void ApplyEventOrganizer(EventOrganizerListing e, WriteEventOrganizerListingRequest r)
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
