using Idtp.Entity.Common;
using Idtp.Entity.Entities;
using Idtp.Entity.Enums;

namespace Idtp.Service.Interfaces.Services;

public sealed record AuthorizedOrganizationContext(
    Organization Organization,
    OrganizationMember Member);

public interface IOrganizationAccessGuard
{
    Task<Result<AuthorizedOrganizationContext>> AuthorizeAsync(
        Guid userId,
        Guid organizationId,
        StakeholderCategory? requiredCategory = null,
        string? requiredPermission = null,
        bool requireVerifiedOrganization = false,
        CancellationToken cancellationToken = default);
}
