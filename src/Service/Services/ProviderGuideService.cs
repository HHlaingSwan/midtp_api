using Idtp.Entity.Common;
using Idtp.Entity.Entities;
using Idtp.Entity.Enums;
using Idtp.Service.Common.Interfaces;
using Idtp.Service.Dtos;
using Idtp.Service.Dtos.Catalog;
using Idtp.Service.Interfaces.Repositories;
using Idtp.Service.Interfaces.Services;

namespace Idtp.Service.Services;

public sealed class ProviderGuideService(
    IGuideRepository guideRepository,
    IOrganizationAccessGuard accessGuard,
    IAuditService auditService,
    ICacheService cacheService,
    IUnitOfWork unitOfWork,
    IClock clock) : IProviderGuideService
{
    public async Task<Result<IReadOnlyList<GuideProfileDto>>> ListGuidesAsync(
        Guid userId,
        Guid organizationId,
        CancellationToken cancellationToken = default)
    {
        var access = await accessGuard.AuthorizeAsync(
            userId,
            organizationId,
            StakeholderCategory.TourGuide,
            cancellationToken: cancellationToken);

        if (access.IsFailure)
        {
            return Result<IReadOnlyList<GuideProfileDto>>.Failure(access.Error!.Value);
        }

        var guides = await guideRepository.ListByOrganizationAsync(organizationId, cancellationToken);
        return Result<IReadOnlyList<GuideProfileDto>>.Success(guides.Select(g => g.ToDto()).ToArray());
    }

    public async Task<Result<GuideProfileDto>> GetGuideAsync(
        Guid userId,
        Guid organizationId,
        Guid guideId,
        CancellationToken cancellationToken = default)
    {
        var access = await accessGuard.AuthorizeAsync(
            userId,
            organizationId,
            StakeholderCategory.TourGuide,
            cancellationToken: cancellationToken);

        if (access.IsFailure)
        {
            return Result<GuideProfileDto>.Failure(access.Error!.Value);
        }

        var guide = await guideRepository.GetByIdAsync(guideId, cancellationToken);
        if (guide is null || guide.OrganizationId != organizationId)
        {
            return Result<GuideProfileDto>.Failure(AppError.NotFound("guide_not_found", "Guide profile was not found."));
        }

        return Result<GuideProfileDto>.Success(guide.ToDto());
    }

    public async Task<Result<GuideProfileDto>> CreateGuideAsync(
        Guid userId,
        Guid organizationId,
        WriteGuideProfileRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var access = await accessGuard.AuthorizeAsync(
            userId,
            organizationId,
            StakeholderCategory.TourGuide,
            OrganizationPermissions.CatalogEdit,
            cancellationToken: cancellationToken);

        if (access.IsFailure)
        {
            return Result<GuideProfileDto>.Failure(access.Error!.Value);
        }

        var validation = ValidateGuideInput(request);
        if (validation.IsFailure)
        {
            return Result<GuideProfileDto>.Failure(validation.Error!.Value);
        }

        var guide = new GuideProfile
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            Status = ListingStatus.Draft,
            NameEn = request.NameEn.Trim(),
            NameMy = request.NameMy.Trim(),
            CreatedAt = clock.UtcNow
        };

        ApplyGuideFields(guide, request);
        guideRepository.Add(guide);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<GuideProfileDto>.Success(guide.ToDto());
    }

    public async Task<Result<GuideProfileDto>> UpdateGuideAsync(
        Guid userId,
        Guid organizationId,
        Guid guideId,
        WriteGuideProfileRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var access = await accessGuard.AuthorizeAsync(
            userId,
            organizationId,
            StakeholderCategory.TourGuide,
            OrganizationPermissions.CatalogEdit,
            cancellationToken: cancellationToken);

        if (access.IsFailure)
        {
            return Result<GuideProfileDto>.Failure(access.Error!.Value);
        }

        var validation = ValidateGuideInput(request);
        if (validation.IsFailure)
        {
            return Result<GuideProfileDto>.Failure(validation.Error!.Value);
        }

        var guide = await guideRepository.GetByIdAsync(guideId, cancellationToken);
        if (guide is null || guide.OrganizationId != organizationId)
        {
            return Result<GuideProfileDto>.Failure(AppError.NotFound("guide_not_found", "Guide profile was not found."));
        }

        if (ConcurrencyGuard.Check(guide, request.ExpectedVersion) is { } conflict)
        {
            return Result<GuideProfileDto>.Failure(conflict);
        }

        guide.NameEn = request.NameEn.Trim();
        guide.NameMy = request.NameMy.Trim();
        ApplyGuideFields(guide, request);

        guideRepository.Update(guide);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        if (guide.Status == ListingStatus.Published)
        {
            await cacheService.BumpNamespaceVersionAsync(CacheNamespaces.Catalog, cancellationToken);
        }

        return Result<GuideProfileDto>.Success(guide.ToDto());
    }

    public async Task<Result<GuideProfileDto>> SubmitGuideAsync(
        Guid userId,
        Guid organizationId,
        Guid guideId,
        CancellationToken cancellationToken = default)
    {
        var access = await accessGuard.AuthorizeAsync(
            userId,
            organizationId,
            StakeholderCategory.TourGuide,
            OrganizationPermissions.CatalogSubmit,
            requireVerifiedOrganization: true,
            cancellationToken: cancellationToken);

        if (access.IsFailure)
        {
            return Result<GuideProfileDto>.Failure(access.Error!.Value);
        }

        var guide = await guideRepository.GetByIdAsync(guideId, cancellationToken);
        if (guide is null || guide.OrganizationId != organizationId)
        {
            return Result<GuideProfileDto>.Failure(AppError.NotFound("guide_not_found", "Guide profile was not found."));
        }

        var transition = CatalogWorkflow.SubmitForReview(guide, clock.UtcNow);
        if (transition.IsFailure)
        {
            return Result<GuideProfileDto>.Failure(transition.Error!.Value);
        }

        guideRepository.Update(guide);
        auditService.Record(userId, "catalog.submitted", "TourGuide", guide.Id.ToString("D"), details: new { guide.NameEn });
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<GuideProfileDto>.Success(guide.ToDto());
    }

    public async Task<Result<GuideProfileDto>> WithdrawGuideAsync(
        Guid userId,
        Guid organizationId,
        Guid guideId,
        CancellationToken cancellationToken = default)
    {
        var access = await accessGuard.AuthorizeAsync(
            userId,
            organizationId,
            StakeholderCategory.TourGuide,
            OrganizationPermissions.CatalogSubmit,
            cancellationToken: cancellationToken);

        if (access.IsFailure)
        {
            return Result<GuideProfileDto>.Failure(access.Error!.Value);
        }

        var guide = await guideRepository.GetByIdAsync(guideId, cancellationToken);
        if (guide is null || guide.OrganizationId != organizationId)
        {
            return Result<GuideProfileDto>.Failure(AppError.NotFound("guide_not_found", "Guide profile was not found."));
        }

        var wasPublished = guide.Status == ListingStatus.Published;
        var transition = CatalogWorkflow.WithdrawSubmission(guide);
        if (transition.IsFailure)
        {
            return Result<GuideProfileDto>.Failure(transition.Error!.Value);
        }

        guideRepository.Update(guide);
        auditService.Record(userId, "catalog.withdrawn", "TourGuide", guide.Id.ToString("D"), details: new { guide.NameEn });
        await unitOfWork.SaveChangesAsync(cancellationToken);
        if (wasPublished)
        {
            await cacheService.BumpNamespaceVersionAsync(CacheNamespaces.Catalog, cancellationToken);
        }

        return Result<GuideProfileDto>.Success(guide.ToDto());
    }

    private static Result ValidateGuideInput(WriteGuideProfileRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.NameEn) || string.IsNullOrWhiteSpace(request.NameMy))
        {
            return Result.Failure(AppError.Validation("missing_names", "Both name_en and name_my are required."));
        }

        if (!request.RegionId.HasValue || request.RegionId.Value == Guid.Empty)
        {
            return Result.Failure(AppError.Validation("region_required", "State / Region (region_id) is required."));
        }

        if (request.DailyRate < 0m || (request.HalfDayRate.HasValue && request.HalfDayRate.Value < 0m))
        {
            return Result.Failure(AppError.Validation("invalid_rates", "Guide rates cannot be negative."));
        }

        if (string.IsNullOrWhiteSpace(request.Currency) || request.Currency.Trim().Length != 3)
        {
            return Result.Failure(AppError.Validation("invalid_currency", "Currency must be a 3-letter ISO code."));
        }

        return Result.Success();
    }

    private static void ApplyGuideFields(GuideProfile guide, WriteGuideProfileRequest request)
    {
        guide.RegionId = request.RegionId;
        guide.TownshipId = request.TownshipId;
        guide.DescriptionEn = CatalogWorkflow.TrimOrNull(request.DescriptionEn);
        guide.DescriptionMy = CatalogWorkflow.TrimOrNull(request.DescriptionMy);
        guide.LicenseNumber = CatalogWorkflow.TrimOrNull(request.LicenseNumber);
        guide.LicenseType = CatalogWorkflow.TrimOrNull(request.LicenseType);
        guide.ExperienceYears = request.ExperienceYears;
        guide.Phone = CatalogWorkflow.TrimOrNull(request.Phone);
        guide.Email = CatalogWorkflow.TrimOrNull(request.Email);
        guide.Website = CatalogWorkflow.TrimOrNull(request.Website);
        guide.Languages = CatalogWorkflow.CleanStrings(request.Languages);
        guide.Specialties = CatalogWorkflow.CleanStrings(request.Specialties);
        guide.OperatingRegionIds = CatalogWorkflow.CleanGuids(request.OperatingRegionIds);
        guide.DailyRate = request.DailyRate;
        guide.HalfDayRate = request.HalfDayRate;
        guide.Currency = request.Currency.Trim().ToUpperInvariant();
        guide.ServicePackagesJson = CatalogMappings.SerializeJson(request.ServicePackages ?? []);
        guide.CoverMediaId = request.CoverMediaId;
        guide.GalleryMediaIds = CatalogWorkflow.CleanGuids(request.GalleryMediaIds);
    }
}
