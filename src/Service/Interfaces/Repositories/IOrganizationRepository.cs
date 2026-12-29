using Idtp.Entity.Entities;
using Idtp.Entity.Enums;
using Idtp.Service.Dtos.Organizations;

namespace Idtp.Service.Interfaces.Repositories;

public interface IOrganizationRepository
{
    Task<Organization?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<OrganizationMember?> GetActiveMemberWithOrganizationAsync(
        Guid organizationId,
        Guid userId,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OrganizationMember>> ListActiveMembershipsForUserAsync(
        Guid userId,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OrganizationMember>> ListMembersAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default);
    Task<OrganizationMember?> GetMemberByIdAsync(
        Guid organizationId,
        Guid memberId,
        CancellationToken cancellationToken = default);
    Task<bool> ActiveOrPendingMemberExistsAsync(
        Guid organizationId,
        Guid? userId,
        string? normalizedEmail,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OrganizationMember>> ListPendingInvitationsForEmailAsync(
        string normalizedEmail,
        DateTimeOffset now,
        CancellationToken cancellationToken = default);
    Task<OrganizationMember?> GetPendingInvitationByTokenHashAsync(
        string tokenHash,
        DateTimeOffset now,
        CancellationToken cancellationToken = default);
    Task<bool> HasAnyCatalogListingsAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<OrganizationSummaryDto> Items, int TotalCount)> ListAdminSummariesAsync(
        StakeholderCategory? category,
        OrganizationStatus? status,
        Guid? regionId,
        string? search,
        int offset,
        int limit,
        CancellationToken cancellationToken = default);

    void Add(Organization organization);
    void AddRange(IEnumerable<Organization> organizations);
    void Update(Organization organization);
    void AddMember(OrganizationMember member);
    void AddMembersRange(IEnumerable<OrganizationMember> members);
    void UpdateMember(OrganizationMember member);
}
