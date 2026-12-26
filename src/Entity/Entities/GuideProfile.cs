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
    public string? DescriptionEn { get; set; }
    public string? DescriptionMy { get; set; }

    public string? LicenseNumber { get; set; }
    public string? LicenseType { get; set; }
    public int? ExperienceYears { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Website { get; set; }
    public string? SocialLinksJson { get; set; }

    public string[] Languages { get; set; } = [];
    public string[] Specialties { get; set; } = [];
    public Guid[] OperatingRegionIds { get; set; } = [];

    public decimal DailyRate { get; set; }
    public decimal? HalfDayRate { get; set; }
    public string Currency { get; set; } = "MMK";
    public string? ServicePackagesJson { get; set; }

    public Guid? CoverMediaId { get; set; }
    public Guid[] GalleryMediaIds { get; set; } = [];

    public string? ReviewNote { get; set; }
    public DateTimeOffset? SubmittedAt { get; set; }
    public DateTimeOffset? PublishedAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
}
