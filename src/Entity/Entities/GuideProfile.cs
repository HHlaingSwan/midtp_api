using Idtp.Entity.Common;
using Idtp.Entity.Enums;

namespace Idtp.Entity.Entities;

public sealed class GuideProfile : ICatalogListing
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
    public string? DisplayName { get; set; }
    public string? Gender { get; set; }
    public string? ShortBioEn { get; set; }
    public string? ShortBioMy { get; set; }
    public string? DescriptionEn { get; set; }
    public string? DescriptionMy { get; set; }

    public string? LicenseNumber { get; set; }
    public string? LicenseType { get; set; }
    public DateOnly? LicenseExpiryDate { get; set; }
    public string[] AssociationMemberships { get; set; } = [];
    public bool FirstAidCertified { get; set; }
    public string? FirstAidIssuer { get; set; }
    public string? FirstAidExpiryMonth { get; set; }

    public int? ExperienceYears { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Website { get; set; }
    public string? SocialLinksJson { get; set; }

    public string[] Languages { get; set; } = [];
    public string? LanguageProficienciesJson { get; set; }
    public string? OtherLanguages { get; set; }
    public string[] Specialties { get; set; } = [];
    public Guid[] OperatingRegionIds { get; set; } = [];

    public decimal DailyRate { get; set; }
    public short? FullDayMaxHours { get; set; }
    public decimal? HalfDayRate { get; set; }
    public short? HalfDayMaxHours { get; set; }
    public decimal? OvertimeHourlyRate { get; set; }
    public string Currency { get; set; } = "MMK";
    public string[] FeeInclusions { get; set; } = [];
    public string[] AcceptedGroupTypes { get; set; } = [];
    public string[] PaymentMethods { get; set; } = [];
    public string? ServicePackagesJson { get; set; }

    public Guid? CoverMediaId { get; set; }
    public Guid[] GalleryMediaIds { get; set; } = [];
    public Guid? LicenseMediaId { get; set; }
    public string? IntroVideoUrl { get; set; }

    public string? ReviewNote { get; set; }
    public DateTimeOffset? SubmittedAt { get; set; }
    public DateTimeOffset? PublishedAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
}
