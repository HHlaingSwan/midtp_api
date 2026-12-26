namespace Idtp.Entity.Entities;

public sealed class RolePermission
{
    public Guid RoleId { get; set; }
    public required string PermissionCode { get; set; }

    public Role? Role { get; set; }
    public Permission? Permission { get; set; }
}
