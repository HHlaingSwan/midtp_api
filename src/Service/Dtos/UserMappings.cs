using Idtp.Entity.Entities;
using Idtp.Entity.Enums;
using Idtp.Service.Dtos.AdminUsers;
using Idtp.Service.Dtos.Me;

namespace Idtp.Service.Dtos;

public static class UserMappings
{
    private static UserAssignedRoleDto[] MapAssignedRoles(User user) =>
        user.UserRoles
            .Where(ur => ur.Role is { IsActive: true })
            .Select(ur => new UserAssignedRoleDto(
                ur.Role!.Id,
                ur.Role.Code,
                ur.Role.NameEn,
                ur.Role.NameMy))
            .OrderBy(r => r.NameEn, StringComparer.OrdinalIgnoreCase)
            .ToArray();

    public static CurrentUserDto ToCurrentUserDto(
        this User user,
        IReadOnlyList<OrganizationMember>? memberships = null)
    {
        ArgumentNullException.ThrowIfNull(user);

        var effectivePermissions = user.GetEffectivePermissions();
        var roles = MapAssignedRoles(user);

        var orgDtos = memberships?
            .Where(m => m.Organization is not null)
            .Select(m =>
            {
                var org = m.Organization!;
                var effectiveOrgPerms = m.Role == OrganizationMemberRole.Owner
                    ? OrganizationPermissions.All
                    : m.Permissions;

                return new MyOrganizationMembershipDto(
                    OrganizationId: org.Id,
                    LegalNameEn: org.LegalNameEn,
                    LegalNameMy: org.LegalNameMy,
                    DisplayName: org.GetDisplayName(user.Locale),
                    Category: org.Category.ToString(),
                    OrganizationStatus: org.Status.ToString(),
                    Role: m.Role.ToString(),
                    Permissions: effectiveOrgPerms);
            })
            .ToArray() ?? [];

        return new CurrentUserDto(
            Id: user.Id,
            Email: user.Email,
            Phone: user.Phone,
            DisplayName: user.DisplayName,
            Audience: user.Audience.ToString(),
            Status: user.Status.ToString(),
            IsSuperAdmin: user.IsSuperAdmin,
            Roles: roles,
            Permissions: effectivePermissions,
            Organizations: orgDtos,
            EmailVerified: user.EmailVerified,
            PhoneVerified: user.PhoneVerified,
            Locale: user.Locale,
            NationalityCode: user.NationalityCode,
            RegionId: user.RegionId,
            AssignedRegionIds: user.AssignedRegionIds ?? [],
            AssignedCategories: user.AssignedCategories ?? [],
            Address: user.Address,
            Version: user.Version,
            CreatedAt: user.CreatedAt);
    }

    public static AdminUserSummaryDto ToAdminSummaryDto(this User user)
    {
        ArgumentNullException.ThrowIfNull(user);

        return new AdminUserSummaryDto(
            Id: user.Id,
            Email: user.Email,
            Phone: user.Phone,
            DisplayName: user.DisplayName,
            Audience: user.Audience.ToString(),
            Status: user.Status.ToString(),
            IsSuperAdmin: user.IsSuperAdmin,
            Roles: MapAssignedRoles(user),
            PermissionCount: user.GetEffectivePermissions().Length,
            AssignedRegionIds: user.AssignedRegionIds ?? [],
            AssignedCategories: user.AssignedCategories ?? [],
            Locale: user.Locale,
            LastLoginAt: user.LastLoginAt,
            CreatedAt: user.CreatedAt);
    }

    public static AdminUserDetailDto ToAdminDetailDto(this User user)
    {
        ArgumentNullException.ThrowIfNull(user);

        return new AdminUserDetailDto(
            Id: user.Id,
            Email: user.Email,
            Phone: user.Phone,
            DisplayName: user.DisplayName,
            Audience: user.Audience.ToString(),
            Status: user.Status.ToString(),
            IsSuperAdmin: user.IsSuperAdmin,
            Roles: MapAssignedRoles(user),
            Permissions: user.GetEffectivePermissions(),
            EmailVerified: user.EmailVerified,
            PhoneVerified: user.PhoneVerified,
            Locale: user.Locale,
            NationalityCode: user.NationalityCode,
            RegionId: user.RegionId,
            AssignedRegionIds: user.AssignedRegionIds ?? [],
            AssignedCategories: user.AssignedCategories ?? [],
            Address: user.Address,
            FailedLoginCount: user.FailedLoginCount,
            LockedUntil: user.LockedUntil,
            LastLoginAt: user.LastLoginAt,
            Version: user.Version,
            CreatedAt: user.CreatedAt,
            UpdatedAt: user.UpdatedAt);
    }
}
