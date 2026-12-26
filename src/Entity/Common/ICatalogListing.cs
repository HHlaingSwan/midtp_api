using Idtp.Entity.Enums;

namespace Idtp.Entity.Common;

public interface ICatalogListing : IAuditableEntity, IVersionedEntity
{
    Guid Id { get; set; }
    Guid OrganizationId { get; set; }
    Guid? RegionId { get; set; }
    Guid? TownshipId { get; set; }
    ListingStatus Status { get; set; }
    bool IsFeatured { get; set; }
    int? FeaturedOrder { get; set; }
    string NameEn { get; set; }
    string NameMy { get; set; }
    string? DescriptionEn { get; set; }
    string? DescriptionMy { get; set; }
    Guid? CoverMediaId { get; set; }
    Guid[] GalleryMediaIds { get; set; }
    string? ReviewNote { get; set; }
    DateTimeOffset? SubmittedAt { get; set; }
    DateTimeOffset? PublishedAt { get; set; }
}
