using Idtp.Entity.Enums;

namespace Idtp.Service.Common.Interfaces;

public interface ICurrentUser
{
    bool IsAuthenticated { get; }
    Guid UserId { get; }
    Guid SessionId { get; }
    UserAudience Audience { get; }
    bool IsSuperAdmin { get; }
    IReadOnlySet<string> Permissions { get; }
    bool HasPermission(string permission);
}
