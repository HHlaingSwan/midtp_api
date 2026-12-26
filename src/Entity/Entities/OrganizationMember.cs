using Idtp.Entity.Common;
using Idtp.Entity.Enums;

namespace Idtp.Entity.Entities;

public sealed class OrganizationMember : IAuditableEntity
{
    public Guid Id { get; set; }
    public Guid OrganizationId { get; set; }
    public Organization? Organization { get; set; }

    public Guid? UserId { get; set; }
    public User? User { get; set; }

    public string? InvitedEmail { get; set; }
    public OrganizationMemberRole Role { get; set; } = OrganizationMemberRole.Staff;
    public string[] Permissions { get; set; } = [];
    public OrganizationMemberStatus Status { get; set; } = OrganizationMemberStatus.Invited;

    public string? InviteTokenHash { get; set; }
    public DateTimeOffset? InviteExpiresAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }

    public bool HasPermission(string permission) =>
        Role == OrganizationMemberRole.Owner ||
        Array.Exists(Permissions, p => string.Equals(p, permission, StringComparison.Ordinal));
}
