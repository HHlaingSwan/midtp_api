namespace Idtp.Service.Dtos.AdminUsers;

public sealed record AdminUserSummaryDto(
    Guid Id,
    string? Email,
    string? Phone,
    string? DisplayName,
    string Audience,
    string Status,
    bool IsSuperAdmin,
    IReadOnlyList<UserAssignedRoleDto> Roles,
    int PermissionCount,
    IReadOnlyList<Guid> AssignedRegionIds,
    IReadOnlyList<string> AssignedCategories,
    string Locale,
    DateTimeOffset? LastLoginAt,
    DateTimeOffset CreatedAt);

public sealed record AdminUserDetailDto(
    Guid Id,
    string? Email,
    string? Phone,
    string? DisplayName,
    string Audience,
    string Status,
    bool IsSuperAdmin,
    IReadOnlyList<UserAssignedRoleDto> Roles,
    IReadOnlyList<string> Permissions,
    bool EmailVerified,
    bool PhoneVerified,
    string Locale,
    string? NationalityCode,
    Guid? RegionId,
    IReadOnlyList<Guid> AssignedRegionIds,
    IReadOnlyList<string> AssignedCategories,
    string? Address,
    int FailedLoginCount,
    DateTimeOffset? LockedUntil,
    DateTimeOffset? LastLoginAt,
    uint Version,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt);

public sealed record CreateStaffUserRequest(
    string Email,
    string Password,
    IReadOnlyList<Guid> RoleIds,
    string? DisplayName = null,
    string? Phone = null,
    string? Locale = null,
    IReadOnlyList<Guid>? AssignedRegionIds = null,
    bool AllRegions = false,
    IReadOnlyList<string>? AssignedCategories = null,
    bool AllCategories = false);

public sealed record UpdateUserRegionsRequest(
    IReadOnlyList<Guid> AssignedRegionIds,
    bool AllRegions = false,
    uint? ExpectedVersion = null);

public sealed record UpdateUserCategoriesRequest(
    IReadOnlyList<string> AssignedCategories,
    bool AllCategories = false,
    uint? ExpectedVersion = null);

public sealed record UpdateUserStatusRequest(
    string Status,
    DateTimeOffset? LockedUntil = null,
    uint? ExpectedVersion = null);
