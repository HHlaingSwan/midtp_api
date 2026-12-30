using Idtp.Entity.Enums;

namespace Idtp.Service.Common.Interfaces;

public interface ICurrentUser
{
    bool IsAuthenticated { get; }
    Guid UserId { get; }
    Guid SessionId { get; }
    string? Email { get; }
    string? IpAddress { get; }
    string? TraceId { get; }
    UserAudience Audience { get; }
    bool IsSuperAdmin { get; }
    IReadOnlySet<string> Permissions { get; }
    IReadOnlySet<Guid> AssignedRegionIds { get; }
    IReadOnlySet<string> AssignedCategories { get; }
    bool HasPermission(string permission);
    bool CanAccessRegion(Guid? regionId);
    bool CanAccessCategory(string? listingKind);
}
