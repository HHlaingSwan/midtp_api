using Idtp.Entity.Common;
using Idtp.Entity.Enums;

namespace Idtp.Entity.Entities;

public sealed class Enquiry : IAuditableEntity, IVersionedEntity
{
    public Guid Id { get; set; }
    public uint Version { get; set; }

    public Guid TravelerUserId { get; set; }
    public User? TravelerUser { get; set; }

    public Guid OrganizationId { get; set; }
    public Organization? Organization { get; set; }

    public StakeholderCategory Category { get; set; }
    public Guid TargetId { get; set; }
    public EnquiryStatus Status { get; set; } = EnquiryStatus.Open;

    public required string Subject { get; set; }
    public required string Message { get; set; }
    public string? ContactEmail { get; set; }
    public required string ContactPhone { get; set; }

    public string? ReplyMessage { get; set; }
    public string? PrivateOperatorNote { get; set; }
    public Guid? RepliedByUserId { get; set; }
    public DateTimeOffset? RepliedAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
}
