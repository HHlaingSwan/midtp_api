namespace Idtp.Entity.Entities;

public sealed class Permission
{
    public required string Code { get; set; }
    public required string Scope { get; set; }
    public required string NameEn { get; set; }
    public required string NameMy { get; set; }
    public string? DescriptionEn { get; set; }
    public string? DescriptionMy { get; set; }
    public int SortOrder { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public ICollection<RolePermission> RolePermissions { get; set; } = new List<RolePermission>();
}
