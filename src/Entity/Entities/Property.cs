using Idtp.Entity.Common;
using Idtp.Entity.Enums;

namespace Idtp.Entity.Entities;

public sealed class Property : ICatalogListing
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
    public string? ShortTeaserEn { get; set; }
    public string? ShortTeaserMy { get; set; }
    public string? DescriptionEn { get; set; }
    public string? DescriptionMy { get; set; }

    public AccommodationType PropertyType { get; set; } = AccommodationType.Hotel;
    public int? StarRating { get; set; }
    public short? BuiltYear { get; set; }
    public short? RenovatedYear { get; set; }

    public string? AddressEn { get; set; }
    public string? AddressMy { get; set; }
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Website { get; set; }
    public string? SocialLinksJson { get; set; }

    public TimeOnly? CheckInTime { get; set; }
    public TimeOnly? CheckOutTime { get; set; }
    public string[] Amenities { get; set; } = [];
    public string[] AccessibilityFeatures { get; set; } = [];
    public string? CancellationPolicy { get; set; }
    public string[] PaymentMethods { get; set; } = [];
    public string? HouseRulesEn { get; set; }
    public string? HouseRulesMy { get; set; }

    public Guid? LogoMediaId { get; set; }
    public Guid? CoverMediaId { get; set; }
    public Guid[] GalleryMediaIds { get; set; } = [];

    // Optional per-property license/DICA metadata (falls back to Organization when null)
    public string? LicenseNumber { get; set; }
    public DateOnly? LicenseExpiryDate { get; set; }
    public string? BusinessRegistrationNo { get; set; }
    public Guid? LicenseMediaId { get; set; }

    public string? ReviewNote { get; set; }
    public DateTimeOffset? SubmittedAt { get; set; }
    public DateTimeOffset? PublishedAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }

    public ICollection<RoomType> RoomTypes { get; set; } = new List<RoomType>();
}
