namespace Idtp.Service.Dtos.Catalog;

public sealed record MediaFileDto(
    Guid Id,
    Guid? OrganizationId,
    string Category,
    bool IsExternalLink,
    string Url,
    string? OriginalFileName,
    string ContentType,
    long SizeBytes,
    string? AltTextEn,
    string? AltTextMy,
    DateTimeOffset CreatedAt);

public sealed record CreateMediaLinkRequest(
    Guid? OrganizationId,
    string Category,
    string Url,
    string? AltTextEn = null,
    string? AltTextMy = null);

public sealed record RegionalTipDto(
    Guid Id,
    Guid RegionId,
    Guid AuthorUserId,
    string Status,
    string TipType,
    string TitleEn,
    string TitleMy,
    string ContentEn,
    string ContentMy,
    Guid? CoverMediaId,
    IReadOnlyList<Guid> GalleryMediaIds,
    DateTimeOffset? PublishedAt,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt,
    uint Version);

public sealed record WriteRegionalTipRequest(
    Guid RegionId,
    string TipType,
    string TitleEn,
    string TitleMy,
    string ContentEn,
    string ContentMy,
    Guid? CoverMediaId = null,
    IReadOnlyList<Guid>? GalleryMediaIds = null,
    string Status = "Draft",
    uint? ExpectedVersion = null);

public sealed record CatalogReviewQueueItemDto(
    string ListingKind,
    Guid ListingId,
    Guid OrganizationId,
    Guid? RegionId,
    string NameEn,
    string NameMy,
    string Status,
    DateTimeOffset? SubmittedAt,
    uint Version);

public sealed record CatalogReviewDecisionRequest(
    string Status,
    string? ReviewNote = null,
    uint? ExpectedVersion = null);

public sealed record SetFeaturedListingRequest(
    bool IsFeatured,
    int? FeaturedOrder = null,
    uint? ExpectedVersion = null);

public sealed record FeaturedCandidateDto(
    Guid Id,
    string Kind,
    string NameEn,
    string NameMy,
    bool IsFeatured,
    int? FeaturedOrder,
    uint Version);

public sealed record PublicCatalogCardDto(
    string ListingKind,
    Guid Id,
    Guid OrganizationId,
    Guid? RegionId,
    Guid? TownshipId,
    string Name,
    string NameEn,
    string NameMy,
    string? Summary,
    decimal? StartingPrice,
    string? Currency,
    bool IsFeatured,
    int? FeaturedOrder,
    Guid? CoverMediaId);
