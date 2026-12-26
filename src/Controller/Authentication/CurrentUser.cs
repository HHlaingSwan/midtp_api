using System.Diagnostics;
using System.Security.Claims;
using Idtp.Entity.Enums;
using Idtp.Service.Common.Interfaces;

namespace Idtp.Controller.Authentication;

public sealed class CurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    private HttpContext? HttpContext => httpContextAccessor.HttpContext;
    private ClaimsPrincipal? Principal => HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

    public Guid UserId =>
        Guid.TryParse(Principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
            ? id
            : Guid.Empty;

    public Guid SessionId =>
        Guid.TryParse(Principal?.FindFirstValue(AuthClaims.SessionId), out var id)
            ? id
            : Guid.Empty;

    public string? Email => Principal?.FindFirstValue(ClaimTypes.Email);

    public string? IpAddress => HttpContext?.Connection.RemoteIpAddress?.ToString();

    public string? TraceId =>
        Activity.Current?.TraceId.ToHexString() ?? HttpContext?.TraceIdentifier;

    public UserAudience Audience =>
        Enum.TryParse<UserAudience>(Principal?.FindFirstValue(AuthClaims.Audience), out var audience)
            ? audience
            : UserAudience.PublicUser;

    public bool IsSuperAdmin =>
        string.Equals(Principal?.FindFirstValue(AuthClaims.IsSuperAdmin), "true", StringComparison.Ordinal);

    public IReadOnlySet<string> Permissions =>
        Principal?.FindAll(AuthClaims.Permission).Select(c => c.Value).ToHashSet(StringComparer.Ordinal)
        ?? new HashSet<string>(StringComparer.Ordinal);

    public bool HasPermission(string permission) =>
        IsSuperAdmin || Permissions.Contains(permission);
}
