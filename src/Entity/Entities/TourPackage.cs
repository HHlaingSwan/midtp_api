using Idtp.Entity.Common;
using Idtp.Entity.Enums;

namespace Idtp.Entity.Entities;

public sealed class TourPackage : ICatalogListing
{
    public Guid Id { get; set; }
    public uint Version { get; set; }
    public Guid OrganizationId { get; set; }
    public Organization? Organization { get; set; }

    public Guid? OperatorProfileId { get; set; }
    public TourOperatorProfile? OperatorProfile { get; set; }

    public Guid? RegionId { get; set; }
    public Region? Region { get; set; }
    public Guid? TownshipId { get; set; }
    public Region? Township { get; set; }

    public ListingStatus Status { get; set; } = ListingStatus.Draft;
    public bool IsFeatured { get; set; }
    public int? FeaturedOrder { get; set; }

    public string? PackageCode { get; set; }
    public required string NameEn { get; set; }
    public required string NameMy { get; set; }
    public string? DescriptionEn { get; set; }
    public string? DescriptionMy { get; set; }

    public string? TourType { get; set; }
    public string? DepartureType { get; set; }
    public int DurationDays { get; set; } = 1;
    public int DurationNights { get; set; }
    public decimal PriceAmount { get; set; }
    public string Currency { get; set; } = "MMK";
    public TourPriceBasis PriceBasis { get; set; } = TourPriceBasis.PerPerson;
    public int MinPax { get; set; } = 1;
    public int MaxPax { get; set; } = 10;

    public Guid[] DestinationRegionIds { get; set; } = [];
    public string[] AvailableLanguages { get; set; } = [];
    public string? ItineraryJson { get; set; }
    public string[] Inclusions { get; set; } = [];
    public string[] Exclusions { get; set; } = [];

    public Guid? CoverMediaId { get; set; }
    public Guid[] GalleryMediaIds { get; set; } = [];
    public string? PromoVideoUrl { get; set; }

    public string? ReviewNote { get; set; }
    public DateTimeOffset? SubmittedAt { get; set; }
    public DateTimeOffset? PublishedAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
}
