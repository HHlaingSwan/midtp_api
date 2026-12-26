namespace Idtp.Service.Dtos.AdminUsers;

public sealed record PermissionDto(
    string Code,
    string Scope,
    string NameEn,
    string NameMy,
    string? DescriptionEn,
    string? DescriptionMy,
    int SortOrder);

public sealed record RoleDto(
    Guid Id,
    string Code,
    string Scope,
    string NameEn,
    string NameMy,
    string? DescriptionEn,
    string? DescriptionMy,
    bool IsSystem,
    bool IsActive,
    IReadOnlyList<string> Permissions,
    int AssignedUsersCount,
    uint Version,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt);

public sealed record CreateRoleRequest(
    string Code,
    string NameEn,
    string NameMy,
    string? DescriptionEn = null,
    string? DescriptionMy = null,
    bool IsActive = true,
    IReadOnlyList<string>? Permissions = null);

public sealed record UpdateRoleRequest(
    string NameEn,
    string NameMy,
    string? DescriptionEn = null,
    string? DescriptionMy = null,
    bool IsActive = true,
    IReadOnlyList<string>? Permissions = null,
    uint? ExpectedVersion = null);

public sealed record UserAssignedRoleDto(
    Guid Id,
    string Code,
    string NameEn,
    string NameMy);

public sealed record UpdateUserRolesRequest(
    IReadOnlyList<Guid> RoleIds,
    IReadOnlyList<string>? DirectPermissions = null,
    uint? ExpectedVersion = null);
