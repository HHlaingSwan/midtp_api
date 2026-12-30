using Idtp.Entity.Entities;
using Idtp.Service.Dtos.Catalog;

namespace Idtp.Service.Dtos;

public static class SpecialtyCatalogMappings
{
    public static DiningListingDto ToDto(this DiningListing item)
    {
        ArgumentNullException.ThrowIfNull(item);

        return new DiningListingDto(
            item.Id,
            item.OrganizationId,
            item.RegionId,
            item.TownshipId,
            item.Status.ToString(),
            item.IsFeatured,
            item.FeaturedOrder,
            item.NameEn,
            item.NameMy,
            item.EstablishmentCategory,
            item.ShortTeaserEn,
            item.ShortTeaserMy,
            item.DescriptionEn,
            item.DescriptionMy,
            item.CuisineTypes,
            item.MealTypes,
            item.DietaryOptions,
            item.Amenities,
            item.PaymentMethods,
            item.PriceLevel,
            item.SeatingCapacity,
            item.HasPrivateDiningRooms,
            item.PrivateDiningRoomCount,
            item.ReservationPolicy,
            item.ReservationAvailable,
            item.OpeningHoursJson,
            item.AddressEn,
            item.AddressMy,
            item.Latitude,
            item.Longitude,
            item.Phone,
            item.Email,
            item.Website,
            item.LicenseNumber,
            item.LicenseExpiryDate,
            item.LogoMediaId,
            item.CoverMediaId,
            item.LicenseMediaId,
            item.InteriorMediaIds,
            item.DishMediaIds,
            item.MenuMediaIds,
            item.GalleryMediaIds,
            item.ReviewNote,
            item.SubmittedAt,
            item.PublishedAt,
            item.CreatedAt,
            item.UpdatedAt,
            item.Version);
    }

    public static WellnessListingDto ToDto(this WellnessListing item)
    {
        ArgumentNullException.ThrowIfNull(item);

        return new WellnessListingDto(
            item.Id, item.OrganizationId, item.RegionId, item.TownshipId, item.Status.ToString(),
            item.IsFeatured, item.FeaturedOrder, item.NameEn, item.NameMy, item.DescriptionEn, item.DescriptionMy,
            item.WellnessCategory, item.Facilities, item.ServicesJson, item.OpeningHoursJson, item.StartingPrice, item.Currency,
            item.AddressEn, item.AddressMy, item.Latitude, item.Longitude, item.Phone, item.Email, item.Website,
            item.CoverMediaId, item.GalleryMediaIds, item.ReviewNote, item.SubmittedAt, item.PublishedAt,
            item.CreatedAt, item.UpdatedAt, item.Version);
    }

    public static NightlifeListingDto ToDto(this NightlifeListing item)
    {
        ArgumentNullException.ThrowIfNull(item);

        return new NightlifeListingDto(
            item.Id, item.OrganizationId, item.RegionId, item.TownshipId, item.Status.ToString(),
            item.IsFeatured, item.FeaturedOrder, item.NameEn, item.NameMy, item.DescriptionEn, item.DescriptionMy,
            item.VenueType, item.Highlights, item.MinAge, item.DressCode, item.OpeningHoursJson, item.EntryFee, item.Currency,
            item.AddressEn, item.AddressMy, item.Latitude, item.Longitude, item.Phone, item.Email, item.Website,
            item.CoverMediaId, item.GalleryMediaIds, item.ReviewNote, item.SubmittedAt, item.PublishedAt,
            item.CreatedAt, item.UpdatedAt, item.Version);
    }

    public static GroundTransportListingDto ToDto(this GroundTransportListing item)
    {
        ArgumentNullException.ThrowIfNull(item);

        return new GroundTransportListingDto(
            item.Id, item.OrganizationId, item.RegionId, item.TownshipId, item.Status.ToString(),
            item.IsFeatured, item.FeaturedOrder, item.NameEn, item.NameMy, item.DescriptionEn, item.DescriptionMy,
            item.TransportTypes, item.WithDriverAvailable, item.SelfDriveAvailable, item.ServiceRegionIds,
            item.FleetRatesJson, item.StartingDailyRate, item.Currency, item.AddressEn, item.AddressMy,
            item.Phone, item.Email, item.Website, item.CoverMediaId, item.GalleryMediaIds, item.ReviewNote,
            item.SubmittedAt, item.PublishedAt, item.CreatedAt, item.UpdatedAt, item.Version);
    }

    public static RetailListingDto ToDto(this RetailListing item)
    {
        ArgumentNullException.ThrowIfNull(item);

        return new RetailListingDto(
            item.Id, item.OrganizationId, item.RegionId, item.TownshipId, item.Status.ToString(),
            item.IsFeatured, item.FeaturedOrder, item.NameEn, item.NameMy, item.DescriptionEn, item.DescriptionMy,
            item.ProductCategories, item.LocalArtisanVerified, item.PaymentMethods, item.InternationalShipping,
            item.OpeningHoursJson, item.AddressEn, item.AddressMy, item.Latitude, item.Longitude,
            item.Phone, item.Email, item.Website, item.CoverMediaId, item.GalleryMediaIds, item.ReviewNote,
            item.SubmittedAt, item.PublishedAt, item.CreatedAt, item.UpdatedAt, item.Version);
    }

    public static EventOrganizerListingDto ToDto(this EventOrganizerListing item)
    {
        ArgumentNullException.ThrowIfNull(item);

        return new EventOrganizerListingDto(
            item.Id, item.OrganizationId, item.RegionId, item.TownshipId, item.Status.ToString(),
            item.IsFeatured, item.FeaturedOrder, item.NameEn, item.NameMy, item.DescriptionEn, item.DescriptionMy,
            item.EventTypes, item.MaxAttendeeCapacity, item.ServiceRegionIds, item.PackagesJson,
            item.AddressEn, item.AddressMy, item.Phone, item.Email, item.Website,
            item.CoverMediaId, item.GalleryMediaIds, item.ReviewNote, item.SubmittedAt, item.PublishedAt,
            item.CreatedAt, item.UpdatedAt, item.Version);
    }

    public static RegionalTipDto ToDto(this RegionalTip tip)
    {
        ArgumentNullException.ThrowIfNull(tip);

        return new RegionalTipDto(
            tip.Id, tip.RegionId, tip.AuthorUserId, tip.Status.ToString(), tip.TipType.ToString(),
            tip.TitleEn, tip.TitleMy, tip.ContentEn, tip.ContentMy, tip.CoverMediaId, tip.GalleryMediaIds,
            tip.PublishedAt, tip.CreatedAt, tip.UpdatedAt, tip.Version);
    }
}
