using System.Text.Json;
using Idtp.Entity.Entities;
using Idtp.Service.Dtos.Catalog;

namespace Idtp.Service.Dtos;

public static class CatalogMappings
{
    public static MediaFileDto ToDto(this MediaFile media)
    {
        ArgumentNullException.ThrowIfNull(media);

        var url = media.IsExternalLink
            ? media.StoragePathOrUrl
            : $"/api/v1/media/{media.Id}/content";

        return new MediaFileDto(
            Id: media.Id,
            OrganizationId: media.OrganizationId,
            Category: media.Category.ToString(),
            IsExternalLink: media.IsExternalLink,
            Url: url,
            OriginalFileName: media.OriginalFileName,
            ContentType: media.ContentType,
            SizeBytes: media.SizeBytes,
            AltTextEn: media.AltTextEn,
            AltTextMy: media.AltTextMy,
            CreatedAt: media.CreatedAt);
    }

    public static RoomTypeDto ToDto(this RoomType room)
    {
        ArgumentNullException.ThrowIfNull(room);

        var beds = DeserializeOrDefault<List<RoomBedItemDto>>(room.BedsJson) ?? [];

        return new RoomTypeDto(
            Id: room.Id,
            PropertyId: room.PropertyId,
            Status: room.Status.ToString(),
            RoomCategory: room.RoomCategory,
            NameEn: room.NameEn,
            NameMy: room.NameMy,
            DescriptionEn: room.DescriptionEn,
            DescriptionMy: room.DescriptionMy,
            MaxGuests: room.MaxGuests,
            MaxAdults: room.MaxAdults,
            MaxChildren: room.MaxChildren,
            TotalRooms: room.TotalRooms,
            BasePrice: room.BasePrice,
            Currency: room.Currency,
            BreakfastIncluded: room.BreakfastIncluded,
            Beds: beds,
            Amenities: room.Amenities,
            GalleryMediaIds: room.GalleryMediaIds,
            CreatedAt: room.CreatedAt,
            UpdatedAt: room.UpdatedAt,
            Version: room.Version);
    }

    public static PropertyDto ToDto(this Property property)
    {
        ArgumentNullException.ThrowIfNull(property);

        var socialLinks = DeserializeOrDefault<Dictionary<string, string>>(property.SocialLinksJson);
        var rooms = property.RoomTypes.Select(r => r.ToDto()).ToArray();

        return new PropertyDto(
            Id: property.Id,
            OrganizationId: property.OrganizationId,
            RegionId: property.RegionId,
            TownshipId: property.TownshipId,
            Status: property.Status.ToString(),
            IsFeatured: property.IsFeatured,
            FeaturedOrder: property.FeaturedOrder,
            NameEn: property.NameEn,
            NameMy: property.NameMy,
            ShortTeaserEn: property.ShortTeaserEn,
            ShortTeaserMy: property.ShortTeaserMy,
            DescriptionEn: property.DescriptionEn,
            DescriptionMy: property.DescriptionMy,
            PropertyType: property.PropertyType.ToString(),
            StarRating: property.StarRating,
            BuiltYear: property.BuiltYear,
            RenovatedYear: property.RenovatedYear,
            AddressEn: property.AddressEn,
            AddressMy: property.AddressMy,
            Latitude: property.Latitude,
            Longitude: property.Longitude,
            Phone: property.Phone,
            Email: property.Email,
            Website: property.Website,
            SocialLinks: socialLinks,
            CheckInTime: property.CheckInTime,
            CheckOutTime: property.CheckOutTime,
            Amenities: property.Amenities,
            AccessibilityFeatures: property.AccessibilityFeatures,
            CancellationPolicy: property.CancellationPolicy,
            PaymentMethods: property.PaymentMethods,
            HouseRulesEn: property.HouseRulesEn,
            HouseRulesMy: property.HouseRulesMy,
            LogoMediaId: property.LogoMediaId,
            CoverMediaId: property.CoverMediaId,
            GalleryMediaIds: property.GalleryMediaIds,
            LicenseNumber: property.LicenseNumber,
            LicenseExpiryDate: property.LicenseExpiryDate,
            BusinessRegistrationNo: property.BusinessRegistrationNo,
            LicenseMediaId: property.LicenseMediaId,
            ReviewNote: property.ReviewNote,
            SubmittedAt: property.SubmittedAt,
            PublishedAt: property.PublishedAt,
            RoomTypes: rooms,
            CreatedAt: property.CreatedAt,
            UpdatedAt: property.UpdatedAt,
            Version: property.Version);
    }

    public static TourOperatorProfileDto ToDto(this TourOperatorProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);

        var socialLinks = DeserializeOrDefault<Dictionary<string, string>>(profile.SocialLinksJson);

        return new TourOperatorProfileDto(
            Id: profile.Id,
            OrganizationId: profile.OrganizationId,
            RegionId: profile.RegionId,
            TownshipId: profile.TownshipId,
            Status: profile.Status.ToString(),
            IsFeatured: profile.IsFeatured,
            FeaturedOrder: profile.FeaturedOrder,
            NameEn: profile.NameEn,
            NameMy: profile.NameMy,
            RegisteredNameEn: profile.RegisteredNameEn,
            RegisteredNameMy: profile.RegisteredNameMy,
            YearEstablished: profile.YearEstablished,
            OperatorCategories: profile.OperatorCategories,
            OverviewEn: profile.OverviewEn,
            OverviewMy: profile.OverviewMy,
            DescriptionEn: profile.DescriptionEn,
            DescriptionMy: profile.DescriptionMy,
            LicenseNumber: profile.LicenseNumber,
            LicenseExpiryDate: profile.LicenseExpiryDate,
            DicaRegistrationNumber: profile.DicaRegistrationNumber,
            DicaExpiryDate: profile.DicaExpiryDate,
            AssociationMemberships: profile.AssociationMemberships,
            OtherAssociations: profile.OtherAssociations,
            HasPublicLiabilityInsurance: profile.HasPublicLiabilityInsurance,
            HasTravelAccidentInsurance: profile.HasTravelAccidentInsurance,
            AddressEn: profile.AddressEn,
            AddressMy: profile.AddressMy,
            Latitude: profile.Latitude,
            Longitude: profile.Longitude,
            Phone: profile.Phone,
            Email: profile.Email,
            SupportEmail: profile.SupportEmail,
            Website: profile.Website,
            SocialLinks: socialLinks,
            OperatingRegionIds: profile.OperatingRegionIds,
            Languages: profile.Languages,
            Specialties: profile.Specialties,
            ServiceOfferings: profile.ServiceOfferings,
            DepositPercentage: profile.DepositPercentage,
            CancellationPolicy: profile.CancellationPolicy,
            PaymentMethods: profile.PaymentMethods,
            LogoMediaId: profile.LogoMediaId,
            CoverMediaId: profile.CoverMediaId,
            GalleryMediaIds: profile.GalleryMediaIds,
            PromoVideoUrl: profile.PromoVideoUrl,
            RegionalLicenseMediaId: profile.RegionalLicenseMediaId,
            UmtaLicenseMediaId: profile.UmtaLicenseMediaId,
            MinistryLicenseMediaId: profile.MinistryLicenseMediaId,
            DicaLicenseMediaId: profile.DicaLicenseMediaId,
            UmtaMemberCardMediaId: profile.UmtaMemberCardMediaId,
            ReviewNote: profile.ReviewNote,
            SubmittedAt: profile.SubmittedAt,
            PublishedAt: profile.PublishedAt,
            CreatedAt: profile.CreatedAt,
            UpdatedAt: profile.UpdatedAt,
            Version: profile.Version);
    }

    public static TourPackageDto ToDto(this TourPackage pkg)
    {
        ArgumentNullException.ThrowIfNull(pkg);

        var itinerary = DeserializeOrDefault<List<TourItineraryDayDto>>(pkg.ItineraryJson) ?? [];

        return new TourPackageDto(
            Id: pkg.Id,
            OrganizationId: pkg.OrganizationId,
            OperatorProfileId: pkg.OperatorProfileId,
            RegionId: pkg.RegionId,
            TownshipId: pkg.TownshipId,
            Status: pkg.Status.ToString(),
            IsFeatured: pkg.IsFeatured,
            FeaturedOrder: pkg.FeaturedOrder,
            PackageCode: pkg.PackageCode,
            NameEn: pkg.NameEn,
            NameMy: pkg.NameMy,
            DescriptionEn: pkg.DescriptionEn,
            DescriptionMy: pkg.DescriptionMy,
            TourType: pkg.TourType,
            DepartureType: pkg.DepartureType,
            DurationDays: pkg.DurationDays,
            DurationNights: pkg.DurationNights,
            PriceAmount: pkg.PriceAmount,
            Currency: pkg.Currency,
            PriceBasis: pkg.PriceBasis.ToString(),
            MinPax: pkg.MinPax,
            MaxPax: pkg.MaxPax,
            DestinationRegionIds: pkg.DestinationRegionIds,
            AvailableLanguages: pkg.AvailableLanguages,
            Itinerary: itinerary,
            Inclusions: pkg.Inclusions,
            Exclusions: pkg.Exclusions,
            CoverMediaId: pkg.CoverMediaId,
            GalleryMediaIds: pkg.GalleryMediaIds,
            PromoVideoUrl: pkg.PromoVideoUrl,
            ReviewNote: pkg.ReviewNote,
            SubmittedAt: pkg.SubmittedAt,
            PublishedAt: pkg.PublishedAt,
            CreatedAt: pkg.CreatedAt,
            UpdatedAt: pkg.UpdatedAt,
            Version: pkg.Version);
    }

    public static GuideProfileDto ToDto(this GuideProfile guide)
    {
        ArgumentNullException.ThrowIfNull(guide);

        var packages = DeserializeOrDefault<List<GuideServicePackageDto>>(guide.ServicePackagesJson) ?? [];
        var socialLinks = DeserializeOrDefault<Dictionary<string, string>>(guide.SocialLinksJson);
        var proficiencies = DeserializeOrDefault<List<GuideLanguageProficiencyDto>>(guide.LanguageProficienciesJson) ?? [];

        return new GuideProfileDto(
            Id: guide.Id,
            OrganizationId: guide.OrganizationId,
            RegionId: guide.RegionId,
            TownshipId: guide.TownshipId,
            Status: guide.Status.ToString(),
            IsFeatured: guide.IsFeatured,
            FeaturedOrder: guide.FeaturedOrder,
            NameEn: guide.NameEn,
            NameMy: guide.NameMy,
            DisplayName: guide.DisplayName,
            Gender: guide.Gender,
            ShortBioEn: guide.ShortBioEn,
            ShortBioMy: guide.ShortBioMy,
            DescriptionEn: guide.DescriptionEn,
            DescriptionMy: guide.DescriptionMy,
            LicenseNumber: guide.LicenseNumber,
            LicenseType: guide.LicenseType,
            LicenseExpiryDate: guide.LicenseExpiryDate,
            AssociationMemberships: guide.AssociationMemberships,
            FirstAidCertified: guide.FirstAidCertified,
            FirstAidIssuer: guide.FirstAidIssuer,
            FirstAidExpiryMonth: guide.FirstAidExpiryMonth,
            ExperienceYears: guide.ExperienceYears,
            Phone: guide.Phone,
            Email: guide.Email,
            Website: guide.Website,
            SocialLinks: socialLinks,
            Languages: guide.Languages,
            LanguageProficiencies: proficiencies,
            OtherLanguages: guide.OtherLanguages,
            Specialties: guide.Specialties,
            OperatingRegionIds: guide.OperatingRegionIds,
            DailyRate: guide.DailyRate,
            FullDayMaxHours: guide.FullDayMaxHours,
            HalfDayRate: guide.HalfDayRate,
            HalfDayMaxHours: guide.HalfDayMaxHours,
            OvertimeHourlyRate: guide.OvertimeHourlyRate,
            Currency: guide.Currency,
            FeeInclusions: guide.FeeInclusions,
            AcceptedGroupTypes: guide.AcceptedGroupTypes,
            PaymentMethods: guide.PaymentMethods,
            ServicePackages: packages,
            CoverMediaId: guide.CoverMediaId,
            GalleryMediaIds: guide.GalleryMediaIds,
            LicenseMediaId: guide.LicenseMediaId,
            IntroVideoUrl: guide.IntroVideoUrl,
            ReviewNote: guide.ReviewNote,
            SubmittedAt: guide.SubmittedAt,
            PublishedAt: guide.PublishedAt,
            CreatedAt: guide.CreatedAt,
            UpdatedAt: guide.UpdatedAt,
            Version: guide.Version);
    }

    public static string? SerializeJson<T>(T? value) =>
        value is null ? null : JsonSerializer.Serialize(value);

    public static T? DeserializeOrDefault<T>(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return default;
        }

        try
        {
            return JsonSerializer.Deserialize<T>(json);
        }
        catch (JsonException)
        {
            return default;
        }
    }
}
