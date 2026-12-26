namespace Idtp.Entity.Entities;

public sealed class IdempotencyRecord
{
    public Guid Id { get; set; }
    public required string ScopeKey { get; set; }
    public required string KeyHash { get; set; }
    public required string Route { get; set; }
    public required string RequestHash { get; set; }

    public bool IsCompleted { get; set; }
    public int? StatusCode { get; set; }
    public string? ResponseContentType { get; set; }
    public string? ResponseBody { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
}
