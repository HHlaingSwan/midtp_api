using Idtp.Entity.Entities;
using Idtp.Entity.Enums;
using Idtp.Service.Dtos.AdminUsers;
using Idtp.Service.Dtos.Me;

namespace Idtp.Service.Dtos;

public static class UserMappings
{
    public static CurrentUserDto ToCurrentUserDto(
        this User user,
        IReadOnlyList<OrganizationMember>? memberships = null)
    {
        ArgumentNullException.ThrowIfNull(user);

        var effectivePermissions = user.IsSuperAdmin
            ? PlatformPermissions.All.Select(p => p.Code).ToArray()
            : user.Permissions;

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
            Permissions: effectivePermissions,
            Organizations: orgDtos,
            EmailVerified: user.EmailVerified,
            PhoneVerified: user.PhoneVerified,
            Locale: user.Locale,
            NationalityCode: user.NationalityCode,
            RegionId: user.RegionId,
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
            Permissions: user.Permissions,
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
            Permissions: user.Permissions,
            EmailVerified: user.EmailVerified,
            PhoneVerified: user.PhoneVerified,
            Locale: user.Locale,
            NationalityCode: user.NationalityCode,
            RegionId: user.RegionId,
            Address: user.Address,
            FailedLoginCount: user.FailedLoginCount,
            LockedUntil: user.LockedUntil,
            LastLoginAt: user.LastLoginAt,
            Version: user.Version,
            CreatedAt: user.CreatedAt,
            UpdatedAt: user.UpdatedAt);
    }
}
