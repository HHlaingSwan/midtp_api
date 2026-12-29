using Idtp.DBAccess.Context;
using Idtp.Entity.Entities;
using Idtp.Entity.Enums;
using Idtp.Service.Dtos.Organizations;
using Idtp.Service.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Idtp.DBAccess.Repositories;

internal sealed class OrganizationRepository(AppDbContext dbContext) : IOrganizationRepository
{
    public Task<Organization?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Organizations.FirstOrDefaultAsync(o => o.Id == id, cancellationToken);

    public Task<OrganizationMember?> GetActiveMemberWithOrganizationAsync(
        Guid organizationId,
        Guid userId,
        CancellationToken cancellationToken = default) =>
        dbContext.OrganizationMembers
            .Include(m => m.Organization)
            .AsSingleQuery()
            .FirstOrDefaultAsync(
                m => m.OrganizationId == organizationId &&
                     m.UserId == userId &&
                     m.Status == OrganizationMemberStatus.Active,
                cancellationToken);

    public async Task<IReadOnlyList<OrganizationMember>> ListActiveMembershipsForUserAsync(
        Guid userId,
        CancellationToken cancellationToken = default) =>
        await dbContext.OrganizationMembers
            .Include(m => m.Organization)
            .AsSingleQuery()
            .Where(m => m.UserId == userId && m.Status == OrganizationMemberStatus.Active)
            .OrderBy(m => m.CreatedAt)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<OrganizationMember>> ListMembersAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default) =>
        await dbContext.OrganizationMembers
            .Include(m => m.User)
            .AsSingleQuery()
            .Where(m => m.OrganizationId == organizationId)
            .OrderBy(m => m.Role)
            .ThenBy(m => m.CreatedAt)
            .ToListAsync(cancellationToken);

    public Task<OrganizationMember?> GetMemberByIdAsync(
        Guid organizationId,
        Guid memberId,
        CancellationToken cancellationToken = default) =>
        dbContext.OrganizationMembers
            .Include(m => m.User)
            .AsSingleQuery()
            .FirstOrDefaultAsync(
                m => m.OrganizationId == organizationId && m.Id == memberId,
                cancellationToken);

    public Task<bool> ActiveOrPendingMemberExistsAsync(
        Guid organizationId,
        Guid? userId,
        string? normalizedEmail,
        CancellationToken cancellationToken = default) =>
        dbContext.OrganizationMembers.AnyAsync(
            m => m.OrganizationId == organizationId &&
                 m.Status != OrganizationMemberStatus.Revoked &&
                 ((userId != null && m.UserId == userId.Value) ||
                  (normalizedEmail != null && m.InvitedEmail == normalizedEmail)),
            cancellationToken);

    public async Task<IReadOnlyList<OrganizationMember>> ListPendingInvitationsForEmailAsync(
        string normalizedEmail,
        DateTimeOffset now,
        CancellationToken cancellationToken = default) =>
        await dbContext.OrganizationMembers
            .Include(m => m.Organization)
            .AsSingleQuery()
            .Where(m => m.InvitedEmail == normalizedEmail &&
                        m.Status == OrganizationMemberStatus.Invited &&
                        m.InviteExpiresAt > now)
            .OrderByDescending(m => m.CreatedAt)
            .ToListAsync(cancellationToken);

    public Task<OrganizationMember?> GetPendingInvitationByTokenHashAsync(
        string tokenHash,
        DateTimeOffset now,
        CancellationToken cancellationToken = default) =>
        dbContext.OrganizationMembers
            .Include(m => m.Organization)
            .AsSingleQuery()
            .FirstOrDefaultAsync(
                m => m.InviteTokenHash == tokenHash &&
                     m.Status == OrganizationMemberStatus.Invited &&
                     m.InviteExpiresAt > now,
                cancellationToken);

    public async Task<bool> HasAnyCatalogListingsAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default) =>
        await dbContext.Properties.AnyAsync(x => x.OrganizationId == organizationId, cancellationToken) ||
        await dbContext.TourOperatorProfiles.AnyAsync(x => x.OrganizationId == organizationId, cancellationToken) ||
        await dbContext.TourPackages.AnyAsync(x => x.OrganizationId == organizationId, cancellationToken) ||
        await dbContext.GuideProfiles.AnyAsync(x => x.OrganizationId == organizationId, cancellationToken) ||
        await dbContext.DiningListings.AnyAsync(x => x.OrganizationId == organizationId, cancellationToken) ||
        await dbContext.WellnessListings.AnyAsync(x => x.OrganizationId == organizationId, cancellationToken) ||
        await dbContext.NightlifeListings.AnyAsync(x => x.OrganizationId == organizationId, cancellationToken) ||
        await dbContext.GroundTransportListings.AnyAsync(x => x.OrganizationId == organizationId, cancellationToken) ||
        await dbContext.RetailListings.AnyAsync(x => x.OrganizationId == organizationId, cancellationToken) ||
        await dbContext.EventOrganizerListings.AnyAsync(x => x.OrganizationId == organizationId, cancellationToken);

    public async Task<(IReadOnlyList<OrganizationSummaryDto> Items, int TotalCount)> ListAdminSummariesAsync(
        StakeholderCategory? category,
        OrganizationStatus? status,
        Guid? regionId,
        string? search,
        int offset,
        int limit,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Organizations.AsNoTracking();

        if (category.HasValue)
        {
            query = query.Where(o => o.Category == category.Value);
        }

        if (status.HasValue)
        {
            query = query.Where(o => o.Status == status.Value);
        }

        if (regionId.HasValue)
        {
            query = query.Where(o => o.RegionId == regionId.Value || o.TownshipId == regionId.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search}%";
            query = query.Where(o =>
                EF.Functions.ILike(o.LegalNameEn, pattern) ||
                EF.Functions.ILike(o.LegalNameMy, pattern) ||
                (o.DisplayNameEn != null && EF.Functions.ILike(o.DisplayNameEn, pattern)) ||
                (o.DisplayNameMy != null && EF.Functions.ILike(o.DisplayNameMy, pattern)) ||
                (o.Email != null && EF.Functions.ILike(o.Email, pattern)));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(o => o.CreatedAt)
            .Skip(offset)
            .Take(limit)
            .Select(o => new OrganizationSummaryDto(
                o.Id,
                o.Category.ToString(),
                o.Status.ToString(),
                o.LegalNameEn,
                o.LegalNameMy,
                o.DisplayNameEn,
                o.DisplayNameMy,
                o.RegionId,
                o.LicenseNumber,
                o.Version,
                o.CreatedAt))
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public void Add(Organization organization) => dbContext.Organizations.Add(organization);

    public void AddRange(IEnumerable<Organization> organizations) => dbContext.Organizations.AddRange(organizations);

    public void Update(Organization organization) => dbContext.Organizations.Update(organization);

    public void AddMember(OrganizationMember member) => dbContext.OrganizationMembers.Add(member);

    public void AddMembersRange(IEnumerable<OrganizationMember> members) => dbContext.OrganizationMembers.AddRange(members);

    public void UpdateMember(OrganizationMember member) => dbContext.OrganizationMembers.Update(member);
}
