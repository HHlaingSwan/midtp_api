using Idtp.Entity.Common;
using Idtp.Entity.Enums;
using Idtp.Service.Interfaces.Repositories;
using Idtp.Service.Interfaces.Services;

namespace Idtp.Service.Services;

public sealed class OrganizationAccessGuard(
    IOrganizationRepository organizationRepository) : IOrganizationAccessGuard
{
    public async Task<Result<AuthorizedOrganizationContext>> AuthorizeAsync(
        Guid userId,
        Guid organizationId,
        StakeholderCategory? requiredCategory = null,
        string? requiredPermission = null,
        bool requireVerifiedOrganization = false,
        CancellationToken cancellationToken = default)
    {
        var member = await organizationRepository.GetActiveMemberWithOrganizationAsync(
            organizationId,
            userId,
            cancellationToken);

        if (member?.Organization is null)
        {
            return Result<AuthorizedOrganizationContext>.Failure(
                AppError.Forbidden("not_organization_member", "You do not have active membership in this organization."));
        }

        var organization = member.Organization;
        if (organization.Status == OrganizationStatus.Suspended)
        {
            return Result<AuthorizedOrganizationContext>.Failure(
                AppError.Forbidden("organization_suspended", "This organization is currently suspended."));
        }

        if (requireVerifiedOrganization && organization.Status != OrganizationStatus.Verified)
        {
            return Result<AuthorizedOrganizationContext>.Failure(
                AppError.Forbidden("organization_not_verified", "This action requires a verified organization."));
        }

        if (requiredCategory.HasValue && organization.Category != requiredCategory.Value)
        {
            return Result<AuthorizedOrganizationContext>.Failure(
                AppError.Forbidden(
                    "category_mismatch",
                    $"This organization belongs to '{organization.Category}' and cannot access '{requiredCategory.Value}' features."));
        }

        if (!string.IsNullOrWhiteSpace(requiredPermission) && !member.HasPermission(requiredPermission))
        {
            return Result<AuthorizedOrganizationContext>.Failure(
                AppError.Forbidden(
                    "missing_organization_permission",
                    $"Missing required organization permission '{requiredPermission}'."));
        }

        return Result<AuthorizedOrganizationContext>.Success(
            new AuthorizedOrganizationContext(organization, member));
    }
}
