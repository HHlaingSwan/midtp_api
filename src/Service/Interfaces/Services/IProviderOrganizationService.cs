using Idtp.Entity.Common;
using Idtp.Service.Common.Models;
using Idtp.Service.Dtos.Organizations;

namespace Idtp.Service.Interfaces.Services;

public interface IProviderOrganizationService
{
    Task<Result<IReadOnlyList<OrganizationDto>>> ListMyOrganizationsAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<Result<OrganizationDto>> GetMyOrganizationAsync(
        Guid userId,
        Guid organizationId,
        CancellationToken cancellationToken = default);

    Task<Result<MutationResultDto>> UpdateMyOrganizationAsync(
        Guid userId,
        Guid organizationId,
        UpdateProviderOrganizationRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<MutationResultDto>> UpdateCredentialsAsync(
        Guid userId,
        Guid organizationId,
        UpdateOrganizationCredentialsRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<IReadOnlyList<OrganizationMemberDto>>> ListMembersAsync(
        Guid userId,
        Guid organizationId,
        CancellationToken cancellationToken = default);

    Task<Result<InviteMemberResponse>> InviteMemberAsync(
        Guid userId,
        Guid organizationId,
        InviteOrganizationMemberRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<MutationResultDto>> UpdateMemberAsync(
        Guid userId,
        Guid organizationId,
        Guid memberId,
        UpdateOrganizationMemberRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<IReadOnlyList<PendingInvitationDto>>> ListMyPendingInvitationsAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<Result<MutationResultDto>> AcceptInvitationAsync(
        Guid userId,
        string rawInvitationToken,
        CancellationToken cancellationToken = default);
}
