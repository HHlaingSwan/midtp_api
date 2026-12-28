using Idtp.Entity.Common;
using Idtp.Entity.Entities;
using Idtp.Entity.Enums;
using Idtp.Service.Common.Interfaces;
using Idtp.Service.Dtos;
using Idtp.Service.Dtos.Catalog;
using Idtp.Service.Interfaces.Repositories;
using Idtp.Service.Interfaces.Services;

namespace Idtp.Service.Services;

public sealed class ProviderHotelService(
    IHotelRepository hotelRepository,
    IOrganizationRepository organizationRepository,
    IOrganizationAccessGuard accessGuard,
    IAuditService auditService,
    ICacheService cacheService,
    IUnitOfWork unitOfWork,
    IClock clock) : IProviderHotelService
{
    public async Task<Result<IReadOnlyList<PropertyDto>>> ListHotelsAsync(
        Guid userId,
        Guid organizationId,
        CancellationToken cancellationToken = default)
    {
        var access = await accessGuard.AuthorizeAsync(
            userId,
            organizationId,
            StakeholderCategory.Accommodation,
            cancellationToken: cancellationToken);

        if (access.IsFailure)
        {
            return Result<IReadOnlyList<PropertyDto>>.Failure(access.Error!.Value);
        }

        var items = await hotelRepository.ListByOrganizationAsync(organizationId, cancellationToken);
        return Result<IReadOnlyList<PropertyDto>>.Success(items.Select(p => p.ToDto()).ToArray());
    }

    public async Task<Result<PropertyDto>> GetHotelAsync(
        Guid userId,
        Guid organizationId,
        Guid propertyId,
        CancellationToken cancellationToken = default)
    {
        var access = await accessGuard.AuthorizeAsync(
            userId,
            organizationId,
            StakeholderCategory.Accommodation,
            cancellationToken: cancellationToken);

        if (access.IsFailure)
        {
            return Result<PropertyDto>.Failure(access.Error!.Value);
        }

        var property = await hotelRepository.GetPropertyByIdAsync(propertyId, includeRooms: true, cancellationToken);
        if (property is null || property.OrganizationId != organizationId)
        {
            return Result<PropertyDto>.Failure(AppError.NotFound("hotel_not_found", "Hotel property was not found."));
        }

        return Result<PropertyDto>.Success(property.ToDto());
    }

    public async Task<Result<PropertyDto>> CreateHotelAsync(
        Guid userId,
        Guid organizationId,
        WritePropertyRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var access = await accessGuard.AuthorizeAsync(
            userId,
            organizationId,
            StakeholderCategory.Accommodation,
            OrganizationPermissions.CatalogEdit,
            cancellationToken: cancellationToken);

        if (access.IsFailure)
        {
            return Result<PropertyDto>.Failure(access.Error!.Value);
        }

        var existingProps = await hotelRepository.ListByOrganizationAsync(organizationId, cancellationToken);
        if (existingProps.Count > 0)
        {
            return Result<PropertyDto>.Failure(
                AppError.Conflict(
                    "single_property_per_org",
                    "This business account already has its registered property. To list another hotel, please register a separate business account."));
        }

        var org = await organizationRepository.GetByIdAsync(organizationId, cancellationToken);
        var validation = ValidatePropertyInput(request, out var propertyType);
        if (validation.IsFailure)
        {
            return Result<PropertyDto>.Failure(validation.Error!.Value);
        }

        var property = new Property
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            Status = ListingStatus.Draft,
            NameEn = request.NameEn.Trim(),
            NameMy = request.NameMy.Trim(),
            CreatedAt = clock.UtcNow
        };

        ApplyPropertyFields(property, request, propertyType, org);
        hotelRepository.AddProperty(property);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<PropertyDto>.Success(property.ToDto());
    }

    public async Task<Result<PropertyDto>> UpdateHotelAsync(
        Guid userId,
        Guid organizationId,
        Guid propertyId,
        WritePropertyRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var access = await accessGuard.AuthorizeAsync(
            userId,
            organizationId,
            StakeholderCategory.Accommodation,
            OrganizationPermissions.CatalogEdit,
            cancellationToken: cancellationToken);

        if (access.IsFailure)
        {
            return Result<PropertyDto>.Failure(access.Error!.Value);
        }

        var validation = ValidatePropertyInput(request, out var propertyType);
        if (validation.IsFailure)
        {
            return Result<PropertyDto>.Failure(validation.Error!.Value);
        }

        var property = await hotelRepository.GetPropertyByIdAsync(propertyId, includeRooms: true, cancellationToken);
        if (property is null || property.OrganizationId != organizationId)
        {
            return Result<PropertyDto>.Failure(AppError.NotFound("hotel_not_found", "Hotel property was not found."));
        }

        if (ConcurrencyGuard.Check(property, request.ExpectedVersion) is { } conflict)
        {
            return Result<PropertyDto>.Failure(conflict);
        }

        var org = await organizationRepository.GetByIdAsync(organizationId, cancellationToken);

        property.NameEn = request.NameEn.Trim();
        property.NameMy = request.NameMy.Trim();
        ApplyPropertyFields(property, request, propertyType, org);

        hotelRepository.UpdateProperty(property);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        if (property.Status == ListingStatus.Published)
        {
            await cacheService.BumpNamespaceVersionAsync(CacheNamespaces.Catalog, cancellationToken);
        }

        return Result<PropertyDto>.Success(property.ToDto());
    }

    public async Task<Result<PropertyDto>> SubmitHotelAsync(
        Guid userId,
        Guid organizationId,
        Guid propertyId,
        CancellationToken cancellationToken = default)
    {
        var access = await accessGuard.AuthorizeAsync(
            userId,
            organizationId,
            StakeholderCategory.Accommodation,
            OrganizationPermissions.CatalogSubmit,
            requireVerifiedOrganization: true,
            cancellationToken: cancellationToken);

        if (access.IsFailure)
        {
            return Result<PropertyDto>.Failure(access.Error!.Value);
        }

        var property = await hotelRepository.GetPropertyByIdAsync(propertyId, includeRooms: true, cancellationToken);
        if (property is null || property.OrganizationId != organizationId)
        {
            return Result<PropertyDto>.Failure(AppError.NotFound("hotel_not_found", "Hotel property was not found."));
        }

        var readinessError = ValidateSubmissionReadiness(property);
        if (readinessError.IsFailure)
        {
            return Result<PropertyDto>.Failure(readinessError.Error!.Value);
        }

        var transition = CatalogWorkflow.SubmitForReview(property, clock.UtcNow);
        if (transition.IsFailure)
        {
            return Result<PropertyDto>.Failure(transition.Error!.Value);
        }

        hotelRepository.UpdateProperty(property);
        auditService.Record(userId, "catalog.submitted", "Hotel", property.Id.ToString("D"), details: new { property.NameEn });
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<PropertyDto>.Success(property.ToDto());
    }

    public async Task<Result<PropertyDto>> WithdrawHotelAsync(
        Guid userId,
        Guid organizationId,
        Guid propertyId,
        CancellationToken cancellationToken = default)
    {
        var access = await accessGuard.AuthorizeAsync(
            userId,
            organizationId,
            StakeholderCategory.Accommodation,
            OrganizationPermissions.CatalogSubmit,
            cancellationToken: cancellationToken);

        if (access.IsFailure)
        {
            return Result<PropertyDto>.Failure(access.Error!.Value);
        }

        var property = await hotelRepository.GetPropertyByIdAsync(propertyId, includeRooms: true, cancellationToken);
        if (property is null || property.OrganizationId != organizationId)
        {
            return Result<PropertyDto>.Failure(AppError.NotFound("hotel_not_found", "Hotel property was not found."));
        }

        var wasPublished = property.Status == ListingStatus.Published;
        var transition = CatalogWorkflow.WithdrawSubmission(property);
        if (transition.IsFailure)
        {
            return Result<PropertyDto>.Failure(transition.Error!.Value);
        }

        hotelRepository.UpdateProperty(property);
        auditService.Record(userId, "catalog.withdrawn", "Hotel", property.Id.ToString("D"), details: new { property.NameEn });
        await unitOfWork.SaveChangesAsync(cancellationToken);
        if (wasPublished)
        {
            await cacheService.BumpNamespaceVersionAsync(CacheNamespaces.Catalog, cancellationToken);
        }

        return Result<PropertyDto>.Success(property.ToDto());
    }

    public async Task<Result<RoomTypeDto>> CreateRoomTypeAsync(
        Guid userId,
        Guid organizationId,
        Guid propertyId,
        WriteRoomTypeRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var access = await accessGuard.AuthorizeAsync(
            userId,
            organizationId,
            StakeholderCategory.Accommodation,
            OrganizationPermissions.CatalogEdit,
            cancellationToken: cancellationToken);

        if (access.IsFailure)
        {
            return Result<RoomTypeDto>.Failure(access.Error!.Value);
        }

        var validation = ValidateRoomInput(request, out var roomStatus);
        if (validation.IsFailure)
        {
            return Result<RoomTypeDto>.Failure(validation.Error!.Value);
        }

        var property = await hotelRepository.GetPropertyByIdAsync(propertyId, includeRooms: false, cancellationToken);
        if (property is null || property.OrganizationId != organizationId)
        {
            return Result<RoomTypeDto>.Failure(AppError.NotFound("hotel_not_found", "Hotel property was not found."));
        }

        var room = new RoomType
        {
            Id = Guid.NewGuid(),
            PropertyId = propertyId,
            Status = roomStatus,
            RoomCategory = CatalogWorkflow.TrimOrNull(request.RoomCategory),
            NameEn = request.NameEn.Trim(),
            NameMy = request.NameMy.Trim(),
            DescriptionEn = CatalogWorkflow.TrimOrNull(request.DescriptionEn),
            DescriptionMy = CatalogWorkflow.TrimOrNull(request.DescriptionMy),
            MaxGuests = request.MaxGuests,
            MaxAdults = request.MaxAdults,
            MaxChildren = request.MaxChildren,
            TotalRooms = request.TotalRooms,
            BasePrice = request.BasePrice,
            Currency = request.Currency.Trim().ToUpperInvariant(),
            BreakfastIncluded = request.BreakfastIncluded,
            BedsJson = CatalogMappings.SerializeJson(request.Beds ?? []),
            Amenities = CatalogWorkflow.CleanStrings(request.Amenities),
            GalleryMediaIds = CatalogWorkflow.CleanGuids(request.GalleryMediaIds),
            CreatedAt = clock.UtcNow
        };

        hotelRepository.AddRoomType(room);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        if (property.Status == ListingStatus.Published)
        {
            await cacheService.BumpNamespaceVersionAsync(CacheNamespaces.Catalog, cancellationToken);
        }

        return Result<RoomTypeDto>.Success(room.ToDto());
    }

    public async Task<Result<RoomTypeDto>> UpdateRoomTypeAsync(
        Guid userId,
        Guid organizationId,
        Guid propertyId,
        Guid roomTypeId,
        WriteRoomTypeRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var access = await accessGuard.AuthorizeAsync(
            userId,
            organizationId,
            StakeholderCategory.Accommodation,
            OrganizationPermissions.CatalogEdit,
            cancellationToken: cancellationToken);

        if (access.IsFailure)
        {
            return Result<RoomTypeDto>.Failure(access.Error!.Value);
        }

        var validation = ValidateRoomInput(request, out var roomStatus);
        if (validation.IsFailure)
        {
            return Result<RoomTypeDto>.Failure(validation.Error!.Value);
        }

        var property = await hotelRepository.GetPropertyByIdAsync(propertyId, includeRooms: false, cancellationToken);
        if (property is null || property.OrganizationId != organizationId)
        {
            return Result<RoomTypeDto>.Failure(AppError.NotFound("hotel_not_found", "Hotel property was not found."));
        }

        var room = await hotelRepository.GetRoomTypeByIdAsync(propertyId, roomTypeId, cancellationToken);
        if (room is null)
        {
            return Result<RoomTypeDto>.Failure(AppError.NotFound("room_type_not_found", "Room type was not found."));
        }

        if (ConcurrencyGuard.Check(room, request.ExpectedVersion) is { } conflict)
        {
            return Result<RoomTypeDto>.Failure(conflict);
        }

        room.Status = roomStatus;
        room.RoomCategory = CatalogWorkflow.TrimOrNull(request.RoomCategory);
        room.NameEn = request.NameEn.Trim();
        room.NameMy = request.NameMy.Trim();
        room.DescriptionEn = CatalogWorkflow.TrimOrNull(request.DescriptionEn);
        room.DescriptionMy = CatalogWorkflow.TrimOrNull(request.DescriptionMy);
        room.MaxGuests = request.MaxGuests;
        room.MaxAdults = request.MaxAdults;
        room.MaxChildren = request.MaxChildren;
        room.TotalRooms = request.TotalRooms;
        room.BasePrice = request.BasePrice;
        room.Currency = request.Currency.Trim().ToUpperInvariant();
        room.BreakfastIncluded = request.BreakfastIncluded;
        room.BedsJson = CatalogMappings.SerializeJson(request.Beds ?? []);
        room.Amenities = CatalogWorkflow.CleanStrings(request.Amenities);
        room.GalleryMediaIds = CatalogWorkflow.CleanGuids(request.GalleryMediaIds);

        hotelRepository.UpdateRoomType(room);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        if (property.Status == ListingStatus.Published)
        {
            await cacheService.BumpNamespaceVersionAsync(CacheNamespaces.Catalog, cancellationToken);
        }

        return Result<RoomTypeDto>.Success(room.ToDto());
    }

    public async Task<Result> DeleteRoomTypeAsync(
        Guid userId,
        Guid organizationId,
        Guid propertyId,
        Guid roomTypeId,
        CancellationToken cancellationToken = default)
    {
        var access = await accessGuard.AuthorizeAsync(
            userId,
            organizationId,
            StakeholderCategory.Accommodation,
            OrganizationPermissions.CatalogEdit,
            cancellationToken: cancellationToken);

        if (access.IsFailure)
        {
            return Result.Failure(access.Error!.Value);
        }

        var property = await hotelRepository.GetPropertyByIdAsync(propertyId, includeRooms: false, cancellationToken);
        if (property is null || property.OrganizationId != organizationId)
        {
            return Result.Failure(AppError.NotFound("hotel_not_found", "Hotel property was not found."));
        }

        var room = await hotelRepository.GetRoomTypeByIdAsync(propertyId, roomTypeId, cancellationToken);
        if (room is null)
        {
            return Result.Failure(AppError.NotFound("room_type_not_found", "Room type was not found."));
        }

        hotelRepository.RemoveRoomType(room);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        if (property.Status == ListingStatus.Published)
        {
            await cacheService.BumpNamespaceVersionAsync(CacheNamespaces.Catalog, cancellationToken);
        }

        return Result.Success();
    }

    private static Result ValidatePropertyInput(WritePropertyRequest request, out AccommodationType propertyType)
    {
        propertyType = AccommodationType.Hotel;

        if (string.IsNullOrWhiteSpace(request.NameEn) || string.IsNullOrWhiteSpace(request.NameMy))
        {
            return Result.Failure(AppError.Validation("missing_names", "Both name_en and name_my are required."));
        }

        if (!request.RegionId.HasValue || request.RegionId.Value == Guid.Empty)
        {
            return Result.Failure(AppError.Validation("region_required", "State / Region (region_id) is required."));
        }

        if (!Enum.TryParse(request.PropertyType, ignoreCase: true, out propertyType))
        {
            return Result.Failure(AppError.Validation("invalid_property_type", "Unknown accommodation property_type."));
        }

        if (request.StarRating is < 1 or > 5)
        {
            return Result.Failure(AppError.Validation("invalid_star_rating", "star_rating must be between 1 and 5."));
        }

        if ((request.ShortTeaserEn?.Trim().Length ?? 0) > 250 || (request.ShortTeaserMy?.Trim().Length ?? 0) > 250)
        {
            return Result.Failure(AppError.Validation("teaser_too_long", "Short teaser must be 250 characters or fewer."));
        }

        return Result.Success();
    }

    private static Result ValidateSubmissionReadiness(Property property)
    {
        if (!property.CoverMediaId.HasValue)
        {
            return Result.Failure(AppError.Validation("cover_photo_required", "A cover photo is required before submitting for review."));
        }

        if (property.GalleryMediaIds.Length < 5)
        {
            return Result.Failure(AppError.Validation("gallery_photos_minimum", "At least 5 exterior & facilities gallery photos are required before submitting."));
        }

        if (property.RoomTypes.Count == 0)
        {
            return Result.Failure(AppError.Validation("room_type_required", "At least one room type is required before submitting."));
        }

        var incompleteRoom = property.RoomTypes.FirstOrDefault(r => r.GalleryMediaIds.Length < 3);
        if (incompleteRoom is not null)
        {
            return Result.Failure(AppError.Validation("room_photos_minimum", $"Room type '{incompleteRoom.NameEn}' must have at least 3 room photos before submitting."));
        }

        return Result.Success();
    }

    private static Result ValidateRoomInput(WriteRoomTypeRequest request, out ListingStatus status)
    {
        status = ListingStatus.Published;

        if (string.IsNullOrWhiteSpace(request.NameEn) || string.IsNullOrWhiteSpace(request.NameMy))
        {
            return Result.Failure(AppError.Validation("missing_names", "Both name_en and name_my are required."));
        }

        if (!Enum.TryParse(request.Status, ignoreCase: true, out status))
        {
            return Result.Failure(AppError.Validation("invalid_status", "Invalid room type status."));
        }

        if (request.MaxGuests < 1 || request.TotalRooms < 1 || request.BasePrice < 0m)
        {
            return Result.Failure(AppError.Validation("invalid_room_numbers", "max_guests >= 1, total_rooms >= 1, and non-negative base_price are required."));
        }

        if (string.IsNullOrWhiteSpace(request.Currency) || request.Currency.Trim().Length != 3)
        {
            return Result.Failure(AppError.Validation("invalid_currency", "Currency must be a 3-letter ISO code (e.g., MMK, USD)."));
        }

        return Result.Success();
    }

    private static void ApplyPropertyFields(
        Property property,
        WritePropertyRequest request,
        AccommodationType propertyType,
        Organization? organization = null)
    {
        // Official State/Region & Township are governed by the Business Account registration when set
        property.RegionId = organization?.RegionId ?? request.RegionId;
        property.TownshipId = organization?.RegionId is not null
            ? organization.TownshipId
            : request.TownshipId;
        property.ShortTeaserEn = CatalogWorkflow.TrimOrNull(request.ShortTeaserEn);
        property.ShortTeaserMy = CatalogWorkflow.TrimOrNull(request.ShortTeaserMy);
        property.DescriptionEn = CatalogWorkflow.TrimOrNull(request.DescriptionEn);
        property.DescriptionMy = CatalogWorkflow.TrimOrNull(request.DescriptionMy);
        property.PropertyType = propertyType;
        property.StarRating = request.StarRating;
        property.BuiltYear = request.BuiltYear;
        property.RenovatedYear = request.RenovatedYear;
        property.AddressEn = CatalogWorkflow.TrimOrNull(request.AddressEn);
        property.AddressMy = CatalogWorkflow.TrimOrNull(request.AddressMy);
        property.Latitude = request.Latitude;
        property.Longitude = request.Longitude;
        property.Phone = CatalogWorkflow.TrimOrNull(request.Phone);
        property.Email = CatalogWorkflow.TrimOrNull(request.Email);
        property.Website = CatalogWorkflow.TrimOrNull(request.Website);
        property.SocialLinksJson = CatalogMappings.SerializeJson(request.SocialLinks);
        property.CheckInTime = request.CheckInTime;
        property.CheckOutTime = request.CheckOutTime;
        property.Amenities = CatalogWorkflow.CleanStrings(request.Amenities);
        property.AccessibilityFeatures = CatalogWorkflow.CleanStrings(request.AccessibilityFeatures);
        property.CancellationPolicy = CatalogWorkflow.TrimOrNull(request.CancellationPolicy);
        property.PaymentMethods = CatalogWorkflow.CleanStrings(request.PaymentMethods);
        property.HouseRulesEn = CatalogWorkflow.TrimOrNull(request.HouseRulesEn);
        property.HouseRulesMy = CatalogWorkflow.TrimOrNull(request.HouseRulesMy);
        property.LogoMediaId = request.LogoMediaId;
        property.CoverMediaId = request.CoverMediaId;
        property.GalleryMediaIds = CatalogWorkflow.CleanGuids(request.GalleryMediaIds);
        property.LicenseNumber = CatalogWorkflow.TrimOrNull(request.LicenseNumber);
        property.LicenseExpiryDate = request.LicenseExpiryDate;
        property.BusinessRegistrationNo = CatalogWorkflow.TrimOrNull(request.BusinessRegistrationNo);
        property.LicenseMediaId = request.LicenseMediaId;
    }
}
