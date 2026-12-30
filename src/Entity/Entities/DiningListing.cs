using Idtp.Entity.Common;
using Idtp.Entity.Enums;

namespace Idtp.Entity.Entities;

public sealed class DiningListing : ICatalogListing
{
    public Guid Id { get; set; }
    public uint Version { get; set; }
    public Guid OrganizationId { get; set; }
    public Organization? Organization { get; set; }

    public Guid? RegionId { get; set; }
    public Region? Region { get; set; }
    public Guid? TownshipId { get; set; }
    public Region? Township { get; set; }

    public ListingStatus Status { get; set; } = ListingStatus.Draft;
    public bool IsFeatured { get; set; }
    public int? FeaturedOrder { get; set; }

    public required string NameEn { get; set; }
    public required string NameMy { get; set; }
    public string? EstablishmentCategory { get; set; }
    public string? ShortTeaserEn { get; set; }
    public string? ShortTeaserMy { get; set; }
    public string? DescriptionEn { get; set; }
    public string? DescriptionMy { get; set; }

    public string[] CuisineTypes { get; set; } = [];
    public string[] MealTypes { get; set; } = [];
    public string[] DietaryOptions { get; set; } = [];
    public string[] Amenities { get; set; } = [];
    public string[] PaymentMethods { get; set; } = [];
    public string? PriceLevel { get; set; }
    public int? SeatingCapacity { get; set; }
    public bool HasPrivateDiningRooms { get; set; }
    public int? PrivateDiningRoomCount { get; set; }
    public string? ReservationPolicy { get; set; }
    public bool ReservationAvailable { get; set; }
    public string? OpeningHoursJson { get; set; }

    public string? AddressEn { get; set; }
    public string? AddressMy { get; set; }
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Website { get; set; }

    public string? LicenseNumber { get; set; }
    public DateOnly? LicenseExpiryDate { get; set; }
    public Guid? LogoMediaId { get; set; }
    public Guid? CoverMediaId { get; set; }
    public Guid? LicenseMediaId { get; set; }
    public Guid[] InteriorMediaIds { get; set; } = [];
    public Guid[] DishMediaIds { get; set; } = [];
    public Guid[] MenuMediaIds { get; set; } = [];
    public Guid[] GalleryMediaIds { get; set; } = [];

    public string? ReviewNote { get; set; }
    public DateTimeOffset? SubmittedAt { get; set; }
    public DateTimeOffset? PublishedAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
}
