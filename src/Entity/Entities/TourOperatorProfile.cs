using Idtp.Entity.Common;
using Idtp.Entity.Enums;

namespace Idtp.Entity.Entities;

public sealed class TourOperatorProfile : ICatalogListing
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
    public string? RegisteredNameEn { get; set; }
    public string? RegisteredNameMy { get; set; }
    public short? YearEstablished { get; set; }
    public string[] OperatorCategories { get; set; } = [];
    public string? OverviewEn { get; set; }
    public string? OverviewMy { get; set; }
    public string? DescriptionEn { get; set; }
    public string? DescriptionMy { get; set; }

    public string? LicenseNumber { get; set; }
    public DateOnly? LicenseExpiryDate { get; set; }
    public string? DicaRegistrationNumber { get; set; }
    public DateOnly? DicaExpiryDate { get; set; }
    public string[] AssociationMemberships { get; set; } = [];
    public string? OtherAssociations { get; set; }
    public bool HasPublicLiabilityInsurance { get; set; }
    public bool HasTravelAccidentInsurance { get; set; }

    public string? AddressEn { get; set; }
    public string? AddressMy { get; set; }
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? SupportEmail { get; set; }
    public string? Website { get; set; }
    public string? SocialLinksJson { get; set; }

    public Guid[] OperatingRegionIds { get; set; } = [];
    public string[] Languages { get; set; } = [];
    public string[] Specialties { get; set; } = [];
    public string[] ServiceOfferings { get; set; } = [];

    public short? DepositPercentage { get; set; }
    public string? CancellationPolicy { get; set; }
    public string[] PaymentMethods { get; set; } = [];

    public Guid? LogoMediaId { get; set; }
    public Guid? CoverMediaId { get; set; }
    public Guid[] GalleryMediaIds { get; set; } = [];
    public string? PromoVideoUrl { get; set; }
    public Guid? RegionalLicenseMediaId { get; set; }
    public Guid? UmtaLicenseMediaId { get; set; }
    public Guid? MinistryLicenseMediaId { get; set; }
    public Guid? DicaLicenseMediaId { get; set; }
    public Guid? UmtaMemberCardMediaId { get; set; }

    public string? ReviewNote { get; set; }
    public DateTimeOffset? SubmittedAt { get; set; }
    public DateTimeOffset? PublishedAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }

    public ICollection<TourPackage> Packages { get; set; } = new List<TourPackage>();
}
