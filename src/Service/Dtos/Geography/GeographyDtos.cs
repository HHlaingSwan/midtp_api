namespace Idtp.Service.Dtos.Geography;

public sealed record RegionNodeDto(
    Guid Id,
    string Code,
    string Level,
    Guid? ParentId,
    Guid? CountryId,
    string Name,
    string NameEn,
    string NameMy,
    int SortOrder);

public sealed record RegionBreadcrumbItemDto(
    Guid Id,
    string Code,
    string Level,
    string Name);

public sealed record RegionDetailDto(
    Guid Id,
    string Code,
    string Level,
    Guid? ParentId,
    Guid? CountryId,
    string Name,
    string NameEn,
    string NameMy,
    IReadOnlyList<RegionBreadcrumbItemDto> Breadcrumb);

public sealed record RegionTreeNodeDto(
    Guid Id,
    string Code,
    string Level,
    string Name,
    string NameEn,
    string NameMy,
    IReadOnlyList<RegionTreeNodeDto> Children);

public sealed record NationalityDto(
    string CountryCode,
    string Name,
    string NameEn,
    string NameMy);

public sealed record AdminRegionDto(
    Guid Id,
    string Code,
    string Level,
    Guid? ParentId,
    Guid? CountryId,
    string NameEn,
    string NameMy,
    bool IsActive,
    int SortOrder,
    uint Version,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt);

public sealed record CreateRegionRequest(
    string Code,
    string Level,
    Guid? ParentId,
    string NameEn,
    string NameMy,
    bool IsActive = true,
    int SortOrder = 0);

public sealed record UpdateRegionRequest(
    string Code,
    Guid? ParentId,
    string NameEn,
    string NameMy,
    bool IsActive,
    int SortOrder,
    uint? ExpectedVersion = null);
