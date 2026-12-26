using Idtp.Entity.Common;
using Idtp.Entity.Enums;

namespace Idtp.Entity.Entities;

public sealed class Booking : IAuditableEntity, IVersionedEntity
{
    public static readonly TimeSpan PendingLifetime = TimeSpan.FromHours(48);

    public Guid Id { get; set; }
    public uint Version { get; set; }
    public required string BookingCode { get; set; }

    public Guid TravelerUserId { get; set; }
    public User? TravelerUser { get; set; }

    public Guid OrganizationId { get; set; }
    public Organization? Organization { get; set; }

    public Guid? RegionId { get; set; }
    public Region? Region { get; set; }

    public BookingServiceKind ServiceKind { get; set; }
    public Guid TargetId { get; set; }
    public Guid? RoomTypeId { get; set; }

    public BookingStatus Status { get; set; } = BookingStatus.Pending;

    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public int Adults { get; set; } = 1;
    public int Children { get; set; }
    public int UnitsOrPax { get; set; } = 1;

    public decimal UnitPrice { get; set; }
    public decimal TotalAmount { get; set; }
    public string Currency { get; set; } = "MMK";

    public required string TermsSnapshotJson { get; set; }

    public required string TravelerEmail { get; set; }
    public string? TravelerPhone { get; set; }
    public string? TravelerNote { get; set; }

    public Guid? ClaimedByUserId { get; set; }
    public DateTimeOffset? ClaimedAt { get; set; }

    public Guid? DecidedByUserId { get; set; }
    public DateTimeOffset? DecidedAt { get; set; }
    public string? DecisionReason { get; set; }
    public string? PrivateOperatorNote { get; set; }

    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }

    public BookingStatus GetEffectiveStatus(DateTimeOffset now) =>
        Status == BookingStatus.Pending && ExpiresAt <= now
            ? BookingStatus.Expired
            : Status;
}
