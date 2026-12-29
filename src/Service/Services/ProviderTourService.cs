using Idtp.Entity.Common;
using Idtp.Entity.Entities;
using Idtp.Entity.Enums;
using Idtp.Service.Common.Interfaces;
using Idtp.Service.Dtos;
using Idtp.Service.Dtos.Catalog;
using Idtp.Service.Interfaces.Repositories;
using Idtp.Service.Interfaces.Services;

namespace Idtp.Service.Services;

public sealed class ProviderTourService(
    ITourRepository tourRepository,
    IOrganizationAccessGuard accessGuard,
    IAuditService auditService,
    ICacheService cacheService,
    IUnitOfWork unitOfWork,
    IClock clock) : IProviderTourService
{
    public async Task<Result<TourOperatorProfileDto>> GetOperatorProfileAsync(
        Guid userId,
        Guid organizationId,
        CancellationToken cancellationToken = default)
    {
        var access = await accessGuard.AuthorizeAsync(
            userId,
            organizationId,
            StakeholderCategory.TourOperator,
            cancellationToken: cancellationToken);

        if (access.IsFailure)
        {
            return Result<TourOperatorProfileDto>.Failure(access.Error!.Value);
        }

        var profile = await tourRepository.GetOperatorProfileByOrganizationAsync(organizationId, cancellationToken);
        return profile is null
            ? Result<TourOperatorProfileDto>.Failure(AppError.NotFound("operator_profile_not_found", "Tour operator profile has not been created yet."))
            : Result<TourOperatorProfileDto>.Success(profile.ToDto());
    }

    public async Task<Result<TourOperatorProfileDto>> UpsertOperatorProfileAsync(
        Guid userId,
        Guid organizationId,
        WriteTourOperatorProfileRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var access = await accessGuard.AuthorizeAsync(
            userId,
            organizationId,
            StakeholderCategory.TourOperator,
            OrganizationPermissions.CatalogEdit,
            cancellationToken: cancellationToken);

        if (access.IsFailure)
        {
            return Result<TourOperatorProfileDto>.Failure(access.Error!.Value);
        }

        if (string.IsNullOrWhiteSpace(request.NameEn) || string.IsNullOrWhiteSpace(request.NameMy))
        {
            return Result<TourOperatorProfileDto>.Failure(
                AppError.Validation("missing_names", "Both name_en and name_my are required."));
        }

        if (!request.RegionId.HasValue || request.RegionId.Value == Guid.Empty)
        {
            return Result<TourOperatorProfileDto>.Failure(
                AppError.Validation("region_required", "State / Region (region_id) is required."));
        }

        if ((request.OverviewEn?.Trim().Length ?? 0) > 300 || (request.OverviewMy?.Trim().Length ?? 0) > 300)
        {
            return Result<TourOperatorProfileDto>.Failure(
                AppError.Validation("overview_too_long", "Company overview must be 300 characters or fewer."));
        }

        if (request.DepositPercentage is < 0 or > 100)
        {
            return Result<TourOperatorProfileDto>.Failure(
                AppError.Validation("invalid_deposit_percentage", "Booking deposit percentage must be between 0 and 100."));
        }

        var profile = await tourRepository.GetOperatorProfileByOrganizationAsync(organizationId, cancellationToken);
        var isNew = profile is null;

        if (!isNew && ConcurrencyGuard.Check(profile!, request.ExpectedVersion) is { } conflict)
        {
            return Result<TourOperatorProfileDto>.Failure(conflict);
        }

        profile ??= new TourOperatorProfile
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            Status = ListingStatus.Draft,
            NameEn = request.NameEn.Trim(),
            NameMy = request.NameMy.Trim(),
            CreatedAt = clock.UtcNow
        };

        profile.RegionId = request.RegionId;
        profile.TownshipId = request.TownshipId;
        profile.NameEn = request.NameEn.Trim();
        profile.NameMy = request.NameMy.Trim();
        profile.RegisteredNameEn = CatalogWorkflow.TrimOrNull(request.RegisteredNameEn);
        profile.RegisteredNameMy = CatalogWorkflow.TrimOrNull(request.RegisteredNameMy);
        profile.YearEstablished = request.YearEstablished;
        profile.OperatorCategories = CatalogWorkflow.CleanStrings(request.OperatorCategories);
        profile.OverviewEn = CatalogWorkflow.TrimOrNull(request.OverviewEn);
        profile.OverviewMy = CatalogWorkflow.TrimOrNull(request.OverviewMy);
        profile.DescriptionEn = CatalogWorkflow.TrimOrNull(request.DescriptionEn);
        profile.DescriptionMy = CatalogWorkflow.TrimOrNull(request.DescriptionMy);
        profile.LicenseNumber = CatalogWorkflow.TrimOrNull(request.LicenseNumber);
        profile.LicenseExpiryDate = request.LicenseExpiryDate;
        profile.DicaRegistrationNumber = CatalogWorkflow.TrimOrNull(request.DicaRegistrationNumber);
        profile.DicaExpiryDate = request.DicaExpiryDate;
        profile.AssociationMemberships = CatalogWorkflow.CleanStrings(request.AssociationMemberships);
        profile.OtherAssociations = CatalogWorkflow.TrimOrNull(request.OtherAssociations);
        profile.HasPublicLiabilityInsurance = request.HasPublicLiabilityInsurance;
        profile.HasTravelAccidentInsurance = request.HasTravelAccidentInsurance;
        profile.AddressEn = CatalogWorkflow.TrimOrNull(request.AddressEn);
        profile.AddressMy = CatalogWorkflow.TrimOrNull(request.AddressMy);
        profile.Latitude = request.Latitude;
        profile.Longitude = request.Longitude;
        profile.Phone = CatalogWorkflow.TrimOrNull(request.Phone);
        profile.Email = CatalogWorkflow.TrimOrNull(request.Email);
        profile.SupportEmail = CatalogWorkflow.TrimOrNull(request.SupportEmail);
        profile.Website = CatalogWorkflow.TrimOrNull(request.Website);
        profile.SocialLinksJson = CatalogMappings.SerializeJson(request.SocialLinks);
        profile.OperatingRegionIds = CatalogWorkflow.CleanGuids(request.OperatingRegionIds);
        profile.Languages = CatalogWorkflow.CleanStrings(request.Languages);
        profile.Specialties = CatalogWorkflow.CleanStrings(request.Specialties);
        profile.ServiceOfferings = CatalogWorkflow.CleanStrings(request.ServiceOfferings);
        profile.DepositPercentage = request.DepositPercentage;
        profile.CancellationPolicy = CatalogWorkflow.TrimOrNull(request.CancellationPolicy);
        profile.PaymentMethods = CatalogWorkflow.CleanStrings(request.PaymentMethods);
        profile.LogoMediaId = request.LogoMediaId;
        profile.CoverMediaId = request.CoverMediaId;
        profile.GalleryMediaIds = CatalogWorkflow.CleanGuids(request.GalleryMediaIds);
        profile.PromoVideoUrl = CatalogWorkflow.TrimOrNull(request.PromoVideoUrl);
        profile.RegionalLicenseMediaId = request.RegionalLicenseMediaId;
        profile.UmtaLicenseMediaId = request.UmtaLicenseMediaId;
        profile.MinistryLicenseMediaId = request.MinistryLicenseMediaId;
        profile.DicaLicenseMediaId = request.DicaLicenseMediaId;
        profile.UmtaMemberCardMediaId = request.UmtaMemberCardMediaId;

        if (isNew)
        {
            tourRepository.AddOperatorProfile(profile);
        }
        else
        {
            tourRepository.UpdateOperatorProfile(profile);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        if (!isNew && profile.Status == ListingStatus.Published)
        {
            await cacheService.BumpNamespaceVersionAsync(CacheNamespaces.Catalog, cancellationToken);
        }
        return Result<TourOperatorProfileDto>.Success(profile.ToDto());
    }

    public async Task<Result<TourOperatorProfileDto>> SubmitOperatorProfileAsync(
        Guid userId,
        Guid organizationId,
        CancellationToken cancellationToken = default)
    {
        var access = await accessGuard.AuthorizeAsync(
            userId,
            organizationId,
            StakeholderCategory.TourOperator,
            OrganizationPermissions.CatalogSubmit,
            requireVerifiedOrganization: true,
            cancellationToken: cancellationToken);

        if (access.IsFailure)
        {
            return Result<TourOperatorProfileDto>.Failure(access.Error!.Value);
        }

        var profile = await tourRepository.GetOperatorProfileByOrganizationAsync(organizationId, cancellationToken);
        if (profile is null)
        {
            return Result<TourOperatorProfileDto>.Failure(
                AppError.NotFound("operator_profile_not_found", "Tour operator profile was not found."));
        }

        if (!profile.CoverMediaId.HasValue)
        {
            return Result<TourOperatorProfileDto>.Failure(
                AppError.Validation("cover_photo_required", "A high-resolution tour cover photo is required before submitting."));
        }

        if (string.IsNullOrWhiteSpace(profile.LicenseNumber))
        {
            return Result<TourOperatorProfileDto>.Failure(
                AppError.Validation("license_number_required", "Tour business license number (DHT) is required before submitting."));
        }

        var transition = CatalogWorkflow.SubmitForReview(profile, clock.UtcNow);
        if (transition.IsFailure)
        {
            return Result<TourOperatorProfileDto>.Failure(transition.Error!.Value);
        }

        tourRepository.UpdateOperatorProfile(profile);
        auditService.Record(userId, "catalog.submitted", "TourOperator", profile.Id.ToString("D"), details: new { profile.NameEn });
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<TourOperatorProfileDto>.Success(profile.ToDto());
    }

    public async Task<Result<TourOperatorProfileDto>> WithdrawOperatorProfileAsync(
        Guid userId,
        Guid organizationId,
        CancellationToken cancellationToken = default)
    {
        var access = await accessGuard.AuthorizeAsync(
            userId,
            organizationId,
            StakeholderCategory.TourOperator,
            OrganizationPermissions.CatalogSubmit,
            cancellationToken: cancellationToken);

        if (access.IsFailure)
        {
            return Result<TourOperatorProfileDto>.Failure(access.Error!.Value);
        }

        var profile = await tourRepository.GetOperatorProfileByOrganizationAsync(organizationId, cancellationToken);
        if (profile is null)
        {
            return Result<TourOperatorProfileDto>.Failure(
                AppError.NotFound("operator_profile_not_found", "Tour operator profile was not found."));
        }

        var wasPublished = profile.Status == ListingStatus.Published;
        var transition = CatalogWorkflow.WithdrawSubmission(profile);
        if (transition.IsFailure)
        {
            return Result<TourOperatorProfileDto>.Failure(transition.Error!.Value);
        }

        tourRepository.UpdateOperatorProfile(profile);
        auditService.Record(userId, "catalog.withdrawn", "TourOperator", profile.Id.ToString("D"), details: new { profile.NameEn });
        await unitOfWork.SaveChangesAsync(cancellationToken);
        if (wasPublished)
        {
            await cacheService.BumpNamespaceVersionAsync(CacheNamespaces.Catalog, cancellationToken);
        }

        return Result<TourOperatorProfileDto>.Success(profile.ToDto());
    }

    public async Task<Result<IReadOnlyList<TourPackageDto>>> ListPackagesAsync(
        Guid userId,
        Guid organizationId,
        CancellationToken cancellationToken = default)
    {
        var access = await accessGuard.AuthorizeAsync(
            userId,
            organizationId,
            StakeholderCategory.TourOperator,
            cancellationToken: cancellationToken);

        if (access.IsFailure)
        {
            return Result<IReadOnlyList<TourPackageDto>>.Failure(access.Error!.Value);
        }

        var packages = await tourRepository.ListPackagesByOrganizationAsync(organizationId, cancellationToken);
        return Result<IReadOnlyList<TourPackageDto>>.Success(packages.Select(p => p.ToDto()).ToArray());
    }

    public async Task<Result<TourPackageDto>> GetPackageAsync(
        Guid userId,
        Guid organizationId,
        Guid packageId,
        CancellationToken cancellationToken = default)
    {
        var access = await accessGuard.AuthorizeAsync(
            userId,
            organizationId,
            StakeholderCategory.TourOperator,
            cancellationToken: cancellationToken);

        if (access.IsFailure)
        {
            return Result<TourPackageDto>.Failure(access.Error!.Value);
        }

        var pkg = await tourRepository.GetPackageByIdAsync(packageId, cancellationToken);
        if (pkg is null || pkg.OrganizationId != organizationId)
        {
            return Result<TourPackageDto>.Failure(AppError.NotFound("tour_package_not_found", "Tour package was not found."));
        }

        return Result<TourPackageDto>.Success(pkg.ToDto());
    }

    public async Task<Result<TourPackageDto>> CreatePackageAsync(
        Guid userId,
        Guid organizationId,
        WriteTourPackageRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var access = await accessGuard.AuthorizeAsync(
            userId,
            organizationId,
            StakeholderCategory.TourOperator,
            OrganizationPermissions.CatalogEdit,
            cancellationToken: cancellationToken);

        if (access.IsFailure)
        {
            return Result<TourPackageDto>.Failure(access.Error!.Value);
        }

        var validation = ValidatePackageInput(request, out var priceBasis);
        if (validation.IsFailure)
        {
            return Result<TourPackageDto>.Failure(validation.Error!.Value);
        }

        var operatorProfile = await tourRepository.GetOperatorProfileByOrganizationAsync(organizationId, cancellationToken);

        var pkg = new TourPackage
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            OperatorProfileId = operatorProfile?.Id,
            Status = ListingStatus.Draft,
            NameEn = request.NameEn.Trim(),
            NameMy = request.NameMy.Trim(),
            CreatedAt = clock.UtcNow
        };

        ApplyPackageFields(pkg, request, priceBasis);
        tourRepository.AddPackage(pkg);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<TourPackageDto>.Success(pkg.ToDto());
    }

    public async Task<Result<TourPackageDto>> UpdatePackageAsync(
        Guid userId,
        Guid organizationId,
        Guid packageId,
        WriteTourPackageRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var access = await accessGuard.AuthorizeAsync(
            userId,
            organizationId,
            StakeholderCategory.TourOperator,
            OrganizationPermissions.CatalogEdit,
            cancellationToken: cancellationToken);

        if (access.IsFailure)
        {
            return Result<TourPackageDto>.Failure(access.Error!.Value);
        }

        var validation = ValidatePackageInput(request, out var priceBasis);
        if (validation.IsFailure)
        {
            return Result<TourPackageDto>.Failure(validation.Error!.Value);
        }

        var pkg = await tourRepository.GetPackageByIdAsync(packageId, cancellationToken);
        if (pkg is null || pkg.OrganizationId != organizationId)
        {
            return Result<TourPackageDto>.Failure(AppError.NotFound("tour_package_not_found", "Tour package was not found."));
        }

        if (ConcurrencyGuard.Check(pkg, request.ExpectedVersion) is { } conflict)
        {
            return Result<TourPackageDto>.Failure(conflict);
        }

        pkg.NameEn = request.NameEn.Trim();
        pkg.NameMy = request.NameMy.Trim();
        ApplyPackageFields(pkg, request, priceBasis);

        tourRepository.UpdatePackage(pkg);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        if (pkg.Status == ListingStatus.Published)
        {
            await cacheService.BumpNamespaceVersionAsync(CacheNamespaces.Catalog, cancellationToken);
        }

        return Result<TourPackageDto>.Success(pkg.ToDto());
    }

    public Task<Result<TourPackageDto>> SubmitPackageAsync(
        Guid userId,
        Guid organizationId,
        Guid packageId,
        CancellationToken cancellationToken = default) =>
        PublishPackageAsync(userId, organizationId, packageId, cancellationToken);

    public async Task<Result<TourPackageDto>> PublishPackageAsync(
        Guid userId,
        Guid organizationId,
        Guid packageId,
        CancellationToken cancellationToken = default)
    {
        var access = await accessGuard.AuthorizeAsync(
            userId,
            organizationId,
            StakeholderCategory.TourOperator,
            OrganizationPermissions.CatalogSubmit,
            requireVerifiedOrganization: true,
            cancellationToken: cancellationToken);

        if (access.IsFailure)
        {
            return Result<TourPackageDto>.Failure(access.Error!.Value);
        }

        var pkg = await tourRepository.GetPackageByIdAsync(packageId, cancellationToken);
        if (pkg is null || pkg.OrganizationId != organizationId)
        {
            return Result<TourPackageDto>.Failure(AppError.NotFound("tour_package_not_found", "Tour package was not found."));
        }

        if (pkg.Status is not (ListingStatus.Draft or ListingStatus.ReturnedForChanges or ListingStatus.PendingReview))
        {
            return Result<TourPackageDto>.Failure(AppError.Conflict(
                "invalid_status_transition",
                $"Tour package in status '{pkg.Status}' cannot be published."));
        }

        if (string.IsNullOrWhiteSpace(pkg.NameEn) || string.IsNullOrWhiteSpace(pkg.NameMy))
        {
            return Result<TourPackageDto>.Failure(AppError.Validation(
                "bilingual_name_required",
                "Both English (name_en) and Myanmar (name_my) names are required before publishing."));
        }

        if (!pkg.RegionId.HasValue || pkg.RegionId.Value == Guid.Empty)
        {
            return Result<TourPackageDto>.Failure(AppError.Validation(
                "region_required",
                "A State / Region (region_id) is required before publishing a tour package."));
        }

        var now = clock.UtcNow;
        pkg.Status = ListingStatus.Published;
        pkg.PublishedAt = now;
        pkg.ReviewNote = null;

        tourRepository.UpdatePackage(pkg);
        auditService.Record(userId, "catalog.published", "TourPackage", pkg.Id.ToString("D"), details: new { pkg.NameEn });
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await cacheService.BumpNamespaceVersionAsync(CacheNamespaces.Catalog, cancellationToken);

        return Result<TourPackageDto>.Success(pkg.ToDto());
    }

    public async Task<Result<TourPackageDto>> WithdrawPackageAsync(
        Guid userId,
        Guid organizationId,
        Guid packageId,
        CancellationToken cancellationToken = default)
    {
        var access = await accessGuard.AuthorizeAsync(
            userId,
            organizationId,
            StakeholderCategory.TourOperator,
            OrganizationPermissions.CatalogSubmit,
            cancellationToken: cancellationToken);

        if (access.IsFailure)
        {
            return Result<TourPackageDto>.Failure(access.Error!.Value);
        }

        var pkg = await tourRepository.GetPackageByIdAsync(packageId, cancellationToken);
        if (pkg is null || pkg.OrganizationId != organizationId)
        {
            return Result<TourPackageDto>.Failure(AppError.NotFound("tour_package_not_found", "Tour package was not found."));
        }

        if (pkg.Status is not (ListingStatus.PendingReview or ListingStatus.Published))
        {
            return Result<TourPackageDto>.Failure(AppError.Conflict(
                "invalid_status_transition",
                "Only a Published or PendingReview tour package can be returned to Draft."));
        }

        var wasPublished = pkg.Status == ListingStatus.Published;
        pkg.Status = ListingStatus.Draft;

        tourRepository.UpdatePackage(pkg);
        auditService.Record(userId, "catalog.withdrawn", "TourPackage", pkg.Id.ToString("D"), details: new { pkg.NameEn });
        await unitOfWork.SaveChangesAsync(cancellationToken);
        if (wasPublished)
        {
            await cacheService.BumpNamespaceVersionAsync(CacheNamespaces.Catalog, cancellationToken);
        }

        return Result<TourPackageDto>.Success(pkg.ToDto());
    }

    public async Task<Result> DeletePackageAsync(
        Guid userId,
        Guid organizationId,
        Guid packageId,
        CancellationToken cancellationToken = default)
    {
        var access = await accessGuard.AuthorizeAsync(
            userId,
            organizationId,
            StakeholderCategory.TourOperator,
            OrganizationPermissions.CatalogEdit,
            cancellationToken: cancellationToken);

        if (access.IsFailure)
        {
            return Result.Failure(access.Error!.Value);
        }

        var pkg = await tourRepository.GetPackageByIdAsync(packageId, cancellationToken);
        if (pkg is null || pkg.OrganizationId != organizationId)
        {
            return Result.Failure(AppError.NotFound("tour_package_not_found", "Tour package was not found."));
        }

        if (pkg.Status is ListingStatus.Published or ListingStatus.PendingReview)
        {
            return Result.Failure(
                AppError.Conflict(
                    "cannot_delete_active_package",
                    "Withdraw the tour package back to Draft before deleting it."));
        }

        tourRepository.RemovePackage(pkg);
        auditService.Record(userId, "catalog.package_deleted", "TourPackage", pkg.Id.ToString("D"), details: new { pkg.NameEn });
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    private static Result ValidatePackageInput(WriteTourPackageRequest request, out TourPriceBasis priceBasis)
    {
        priceBasis = TourPriceBasis.PerPerson;

        if (string.IsNullOrWhiteSpace(request.NameEn) || string.IsNullOrWhiteSpace(request.NameMy))
        {
            return Result.Failure(AppError.Validation("missing_names", "Both name_en and name_my are required."));
        }

        if (!request.RegionId.HasValue || request.RegionId.Value == Guid.Empty)
        {
            return Result.Failure(AppError.Validation("region_required", "Primary State / Region (region_id) is required."));
        }

        if (!Enum.TryParse(request.PriceBasis, ignoreCase: true, out priceBasis))
        {
            return Result.Failure(AppError.Validation("invalid_price_basis", "price_basis must be PerPerson or PerGroup."));
        }

        if (request.DurationDays < 1 || request.DurationNights < 0 || request.PriceAmount < 0m || request.MinPax < 1 || request.MaxPax < request.MinPax)
        {
            return Result.Failure(AppError.Validation("invalid_package_numbers", "Invalid duration, price, or passenger limits."));
        }

        if (string.IsNullOrWhiteSpace(request.Currency) || request.Currency.Trim().Length != 3)
        {
            return Result.Failure(AppError.Validation("invalid_currency", "Currency must be a 3-letter ISO code."));
        }

        return Result.Success();
    }

    private static void ApplyPackageFields(TourPackage pkg, WriteTourPackageRequest request, TourPriceBasis priceBasis)
    {
        pkg.RegionId = request.RegionId;
        pkg.TownshipId = request.TownshipId;
        pkg.PackageCode = CatalogWorkflow.TrimOrNull(request.PackageCode);
        pkg.DescriptionEn = CatalogWorkflow.TrimOrNull(request.DescriptionEn);
        pkg.DescriptionMy = CatalogWorkflow.TrimOrNull(request.DescriptionMy);
        pkg.TourType = CatalogWorkflow.TrimOrNull(request.TourType);
        pkg.DepartureType = CatalogWorkflow.TrimOrNull(request.DepartureType);
        pkg.DurationDays = request.DurationDays;
        pkg.DurationNights = request.DurationNights;
        pkg.PriceAmount = request.PriceAmount;
        pkg.Currency = request.Currency.Trim().ToUpperInvariant();
        pkg.PriceBasis = priceBasis;
        pkg.MinPax = request.MinPax;
        pkg.MaxPax = request.MaxPax;
        pkg.DestinationRegionIds = CatalogWorkflow.CleanGuids(request.DestinationRegionIds);
        pkg.AvailableLanguages = CatalogWorkflow.CleanStrings(request.AvailableLanguages);
        pkg.ItineraryJson = CatalogMappings.SerializeJson(request.Itinerary ?? []);
        pkg.Inclusions = CatalogWorkflow.CleanStrings(request.Inclusions);
        pkg.Exclusions = CatalogWorkflow.CleanStrings(request.Exclusions);
        pkg.CoverMediaId = request.CoverMediaId;
        pkg.GalleryMediaIds = CatalogWorkflow.CleanGuids(request.GalleryMediaIds);
        pkg.PromoVideoUrl = CatalogWorkflow.TrimOrNull(request.PromoVideoUrl);
    }
}
