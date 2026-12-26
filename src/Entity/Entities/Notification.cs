using Idtp.Entity.Enums;

namespace Idtp.Entity.Entities;

public sealed class Notification
{
    public Guid Id { get; set; }

    public Guid RecipientUserId { get; set; }
    public User? RecipientUser { get; set; }

    public Guid? OrganizationId { get; set; }
    public NotificationType Type { get; set; }

    public required string TitleEn { get; set; }
    public required string TitleMy { get; set; }
    public required string BodyEn { get; set; }
    public required string BodyMy { get; set; }

    public string? ReferenceType { get; set; }
    public Guid? ReferenceId { get; set; }

    public bool IsRead { get; set; }
    public DateTimeOffset? ReadAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
