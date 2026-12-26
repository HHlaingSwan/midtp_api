namespace Idtp.Entity.Entities;

public sealed class AuditLog
{
    public Guid Id { get; set; }
    public Guid? ActorUserId { get; set; }
    public string? ActorEmail { get; set; }

    public required string Action { get; set; }
    public required string EntityType { get; set; }
    public required string EntityId { get; set; }
    public required string Outcome { get; set; }

    public string? DetailsJson { get; set; }
    public string? IpAddress { get; set; }
    public string? TraceId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
