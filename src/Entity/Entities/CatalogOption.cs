using Idtp.Entity.Common;

namespace Idtp.Entity.Entities;

public sealed class CatalogOption : IAuditableEntity, IVersionedEntity
{
    public Guid Id { get; set; }
    public uint Version { get; set; }

    /// <summary>
    /// Option group key: property_category, hotel_amenity, in_room_amenity,
    /// cancellation_policy, payment_method, safety_accessibility, bed_type, room_category.
    /// </summary>
    public required string Group { get; set; }

    /// <summary>
    /// Optional subgroup key (e.g. internet_business, dining_cuisine, recreation_wellness, general_services).
    /// </summary>
    public string? SubGroup { get; set; }

    public required string Code { get; set; }
    public required string NameEn { get; set; }
    public required string NameMy { get; set; }

    /// <summary>
    /// Null for platform-wide seeded/admin options; set for organization-specific custom options (e.g. custom bed types or room categories).
    /// </summary>
    public Guid? OrganizationId { get; set; }
    public Organization? Organization { get; set; }

    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
}
