using Idtp.Service.Dtos.AdminUsers;

namespace Idtp.Service.Dtos.Me;

public sealed record MyOrganizationMembershipDto(
    Guid OrganizationId,
    string LegalNameEn,
    string LegalNameMy,
    string DisplayName,
    string Category,
    string OrganizationStatus,
    string Role,
    IReadOnlyList<string> Permissions);

public sealed record CurrentUserDto(
    Guid Id,
    string? Email,
    string? Phone,
    string? DisplayName,
    string Audience,
    string Status,
    bool IsSuperAdmin,
    IReadOnlyList<UserAssignedRoleDto> Roles,
    IReadOnlyList<string> Permissions,
    IReadOnlyList<MyOrganizationMembershipDto> Organizations,
    bool EmailVerified,
    bool PhoneVerified,
    string Locale,
    string? NationalityCode,
    Guid? RegionId,
    IReadOnlyList<Guid> AssignedRegionIds,
    IReadOnlyList<string> AssignedCategories,
    string? Address,
    uint Version,
    DateTimeOffset CreatedAt);

public sealed record UpdateMyProfileRequest(
    string? DisplayName,
    string? Locale,
    string? NationalityCode,
    Guid? RegionId,
    string? Address,
    uint? ExpectedVersion = null);

public sealed record ChangeMyPasswordRequest(
    string CurrentPassword,
    string NewPassword);
