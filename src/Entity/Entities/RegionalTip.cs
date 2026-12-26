using Idtp.Entity.Common;
using Idtp.Entity.Enums;

namespace Idtp.Entity.Entities;

public sealed class RegionalTip : IAuditableEntity, IVersionedEntity
{
    public Guid Id { get; set; }
    public uint Version { get; set; }
    public Guid RegionId { get; set; }
    public Region? Region { get; set; }

    public Guid AuthorUserId { get; set; }
    public User? AuthorUser { get; set; }

    public ListingStatus Status { get; set; } = ListingStatus.Draft;
    public RegionalTipType TipType { get; set; } = RegionalTipType.General;

    public required string TitleEn { get; set; }
    public required string TitleMy { get; set; }
    public required string ContentEn { get; set; }
    public required string ContentMy { get; set; }

    public Guid? CoverMediaId { get; set; }
    public Guid[] GalleryMediaIds { get; set; } = [];

    public DateTimeOffset? PublishedAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
}
