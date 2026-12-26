using Idtp.Entity.Common;
using Idtp.Entity.Enums;

namespace Idtp.Entity.Entities;

public sealed class Region : IAuditableEntity, IVersionedEntity
{
    public Guid Id { get; set; }
    public uint Version { get; set; }
    public required string Code { get; set; }
    public RegionLevel Level { get; set; }

    public Guid? ParentId { get; set; }
    public Region? Parent { get; set; }

    public Guid? CountryId { get; set; }
    public Region? Country { get; set; }

    public required string NameEn { get; set; }
    public required string NameMy { get; set; }
    public bool IsActive { get; set; } = true;
    public int SortOrder { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }

    public ICollection<Region> Children { get; set; } = new List<Region>();

    public string GetLocalizedName(string locale) =>
        string.Equals(locale, "my", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(NameMy)
            ? NameMy
            : NameEn;
}
