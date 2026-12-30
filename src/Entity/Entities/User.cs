using Idtp.Entity.Common;
using Idtp.Entity.Enums;

namespace Idtp.Entity.Entities;

public sealed class User : IAuditableEntity, IVersionedEntity
{
    public Guid Id { get; set; }
    public uint Version { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? PasswordHash { get; set; }
    public string? GoogleId { get; set; }
    public string? DisplayName { get; set; }

    public UserAudience Audience { get; set; } = UserAudience.PublicUser;
    public UserStatus Status { get; set; } = UserStatus.Active;
    public bool IsSuperAdmin { get; set; }
    public string[] Permissions { get; set; } = [];

    public bool EmailVerified { get; set; }
    public bool PhoneVerified { get; set; }
    public string Locale { get; set; } = "en";
    public string? NationalityCode { get; set; }
    public Guid? RegionId { get; set; }
    public Guid[] AssignedRegionIds { get; set; } = [];
    public string[] AssignedCategories { get; set; } = [];
    public string? Address { get; set; }

    public int FailedLoginCount { get; set; }
    public DateTimeOffset? LockedUntil { get; set; }
    public DateTimeOffset? LastLoginAt { get; set; }

    public string? VerificationTokenHash { get; set; }
    public DateTimeOffset? VerificationExpiresAt { get; set; }
    public string? ResetTokenHash { get; set; }
    public DateTimeOffset? ResetExpiresAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }

    public ICollection<UserSession> Sessions { get; set; } = new List<UserSession>();
    public ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();

    public bool IsLockedOut(DateTimeOffset now) =>
        Status == UserStatus.Disabled ||
        (Status == UserStatus.Locked && (LockedUntil is null || LockedUntil > now)) ||
        (LockedUntil is not null && LockedUntil > now);

    public string[] GetEffectivePermissions()
    {
        if (IsSuperAdmin)
        {
            return PlatformPermissions.All.Select(p => p.Code).ToArray();
        }

        var set = new HashSet<string>(Permissions ?? [], StringComparer.Ordinal);
        foreach (var ur in UserRoles)
        {
            if (ur.Role is { IsActive: true })
            {
                foreach (var rp in ur.Role.RolePermissions)
                {
                    if (!string.IsNullOrWhiteSpace(rp.PermissionCode))
                    {
                        set.Add(rp.PermissionCode);
                    }
                }
            }
        }

        return set.OrderBy(p => p, StringComparer.Ordinal).ToArray();
    }

    public bool HasPermission(string permission) =>
        IsSuperAdmin || GetEffectivePermissions().Contains(permission, StringComparer.Ordinal);

    public bool CanAccessRegion(Guid? regionId)
    {
        if (IsSuperAdmin || AssignedRegionIds is null || AssignedRegionIds.Length == 0)
        {
            return true;
        }

        return regionId.HasValue && AssignedRegionIds.Contains(regionId.Value);
    }

    public bool CanAccessCategory(string? listingKind)
    {
        if (IsSuperAdmin || AssignedCategories is null || AssignedCategories.Length == 0)
        {
            return true;
        }

        var normalized = NormalizeCategory(listingKind);
        return normalized is not null && AssignedCategories.Contains(normalized, StringComparer.OrdinalIgnoreCase);
    }

    public static readonly string[] ValidCategories =
    [
        "Hotel",
        "TourOperator",
        "TourGuide",
        "Dining",
        "Wellness",
        "Nightlife",
        "GroundTransport",
        "Retail",
        "EventOrganizer"
    ];

    public static string? NormalizeCategory(string? listingKind)
    {
        if (string.IsNullOrWhiteSpace(listingKind)) return null;
        return listingKind.Trim().ToLowerInvariant() switch
        {
            "hotel" or "accommodation" or "property" => "Hotel",
            "touroperator" or "tour-operator" or "operator" or "tourpackage" or "tour-package" or "package" => "TourOperator",
            "tourguide" or "tour-guide" or "guide" => "TourGuide",
            "dining" or "restaurant" => "Dining",
            "wellness" or "spa" => "Wellness",
            "nightlife" => "Nightlife",
            "groundtransport" or "ground-transport" or "transport" => "GroundTransport",
            "retail" or "souvenir" => "Retail",
            "eventorganizer" or "event-organizer" or "event" => "EventOrganizer",
            _ => null
        };
    }
}
