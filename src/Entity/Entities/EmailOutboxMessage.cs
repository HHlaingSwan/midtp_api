using Idtp.Entity.Enums;

namespace Idtp.Entity.Entities;

public sealed class EmailOutboxMessage
{
    public Guid Id { get; set; }
    public required string ToEmail { get; set; }
    public required string Subject { get; set; }
    public required string Body { get; set; }

    public EmailOutboxStatus Status { get; set; } = EmailOutboxStatus.Pending;
    public int Attempts { get; set; }
    public DateTimeOffset NextAttemptAt { get; set; }
    public DateTimeOffset? LeasedUntil { get; set; }
    public Guid? LeaseToken { get; set; }
    public string? LastError { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? SentAt { get; set; }
}
