using Idtp.Entity.Common;
using Idtp.Entity.Enums;

namespace Idtp.Entity.Entities;

public sealed class RoomType : IAuditableEntity, IVersionedEntity
{
    public Guid Id { get; set; }
    public uint Version { get; set; }
    public Guid PropertyId { get; set; }
    public Property? Property { get; set; }

    public ListingStatus Status { get; set; } = ListingStatus.Published;
    public string? RoomCategory { get; set; }
    public required string NameEn { get; set; }
    public required string NameMy { get; set; }
    public string? DescriptionEn { get; set; }
    public string? DescriptionMy { get; set; }

    public int MaxGuests { get; set; } = 2;
    public int MaxAdults { get; set; } = 2;
    public int MaxChildren { get; set; }
    public int TotalRooms { get; set; } = 1;

    public decimal BasePrice { get; set; }
    public string Currency { get; set; } = "MMK";
    public bool BreakfastIncluded { get; set; }

    public string? BedsJson { get; set; }
    public string[] Amenities { get; set; } = [];
    public Guid[] GalleryMediaIds { get; set; } = [];

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
}
