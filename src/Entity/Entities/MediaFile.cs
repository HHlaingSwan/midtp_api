using Idtp.Entity.Common;
using Idtp.Entity.Enums;

namespace Idtp.Entity.Entities;

public sealed class MediaFile : IAuditableEntity
{
    public Guid Id { get; set; }
    public Guid? OrganizationId { get; set; }
    public Organization? Organization { get; set; }

    public Guid UploadedByUserId { get; set; }
    public User? UploadedByUser { get; set; }

    public MediaCategory Category { get; set; } = MediaCategory.Gallery;
    public bool IsExternalLink { get; set; }
    public required string StoragePathOrUrl { get; set; }
    public string? OriginalFileName { get; set; }
    public required string ContentType { get; set; }
    public long SizeBytes { get; set; }
    public string? Sha256Hash { get; set; }
    public string? AltTextEn { get; set; }
    public string? AltTextMy { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
}
