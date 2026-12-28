using Idtp.Entity.Common;
using Idtp.Entity.Entities;
using Idtp.Entity.Enums;
using Idtp.Service.Common.Interfaces;
using Idtp.Service.Common.Models;
using Idtp.Service.Dtos;
using Idtp.Service.Dtos.Organizations;
using Idtp.Service.Interfaces.Repositories;
using Idtp.Service.Interfaces.Services;

namespace Idtp.Service.Services;

public sealed class ProviderOrganizationService(
    IOrganizationRepository organizationRepository,
    IUserRepository userRepository,
    IOrganizationAccessGuard accessGuard,
    IEmailSender emailSender,
    IAuditService auditService,
    IUnitOfWork unitOfWork,
    IClock clock) : IProviderOrganizationService
{
    private static readonly TimeSpan InviteLifetime = TimeSpan.FromDays(7);

    public async Task<Result<IReadOnlyList<OrganizationDto>>> ListMyOrganizationsAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var memberships = await organizationRepository.ListActiveMembershipsForUserAsync(userId, cancellationToken);
        var orgs = memberships
            .Where(m => m.Organization is not null)
            .Select(m => m.Organization!.ToDto())
            .ToArray();

        return Result<IReadOnlyList<OrganizationDto>>.Success(orgs);
    }

    public async Task<Result<OrganizationDto>> GetMyOrganizationAsync(
        Guid userId,
        Guid organizationId,
        CancellationToken cancellationToken = default)
    {
        var access = await accessGuard.AuthorizeAsync(userId, organizationId, cancellationToken: cancellationToken);
        return access.IsFailure
            ? Result<OrganizationDto>.Failure(access.Error!.Value)
            : Result<OrganizationDto>.Success(access.Value!.Organization.ToDto());
    }

    public async Task<Result<MutationResultDto>> UpdateMyOrganizationAsync(
        Guid userId,
        Guid organizationId,
        UpdateProviderOrganizationRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var access = await accessGuard.AuthorizeAsync(
            userId,
            organizationId,
            requiredPermission: OrganizationPermissions.CatalogEdit,
            cancellationToken: cancellationToken);

        if (access.IsFailure)
        {
            return Result<MutationResultDto>.Failure(access.Error!.Value);
        }

        var org = access.Value!.Organization;
        if (ConcurrencyGuard.Check(org, request.ExpectedVersion) is { } conflict)
        {
            return Result<MutationResultDto>.Failure(conflict);
        }
        org.DisplayNameEn = TrimOrNull(request.DisplayNameEn);
        org.DisplayNameMy = TrimOrNull(request.DisplayNameMy);
        org.YearEstablished = request.YearEstablished;
        org.RegionId = request.RegionId;
        org.TownshipId = request.TownshipId;
        org.AddressEn = TrimOrNull(request.AddressEn);
        org.AddressMy = TrimOrNull(request.AddressMy);
        org.Phone = TrimOrNull(request.Phone);
        org.Email = TrimOrNull(request.Email);
        org.Website = TrimOrNull(request.Website);
        org.SocialLinksJson = OrganizationMappings.SerializeJson(request.SocialLinks);
        org.LogoMediaId = request.LogoMediaId;
        org.LicenseNumber = TrimOrNull(request.LicenseNumber);

        if (request.ManualBookingEnabled.HasValue)
        {
            org.ManualBookingEnabled = request.ManualBookingEnabled.Value;
        }

        organizationRepository.Update(org);
        auditService.Record(userId, "organization.updated", "Organization", org.Id.ToString("D"));
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<MutationResultDto>.Success(new MutationResultDto(org.Id, org.Status.ToString(), org.Version));
    }

    public async Task<Result<MutationResultDto>> UpdateCredentialsAsync(
        Guid userId,
        Guid organizationId,
        UpdateOrganizationCredentialsRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var access = await accessGuard.AuthorizeAsync(
            userId,
            organizationId,
            requiredPermission: OrganizationPermissions.CatalogEdit,
            cancellationToken: cancellationToken);

        if (access.IsFailure)
        {
            return Result<MutationResultDto>.Failure(access.Error!.Value);
        }

        var org = access.Value!.Organization;
        if (ConcurrencyGuard.Check(org, request.ExpectedVersion) is { } conflict)
        {
            return Result<MutationResultDto>.Failure(conflict);
        }
        org.LicenseNumber = TrimOrNull(request.LicenseNumber);
        org.CredentialsJson = OrganizationMappings.SerializeJson(request.Credentials);

        organizationRepository.Update(org);
        auditService.Record(userId, "organization.credentials_updated", "Organization", org.Id.ToString("D"), details: new { Count = request.Credentials.Count });
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<MutationResultDto>.Success(new MutationResultDto(org.Id, org.Status.ToString(), org.Version));
    }

    public async Task<Result<IReadOnlyList<OrganizationMemberDto>>> ListMembersAsync(
        Guid userId,
        Guid organizationId,
        CancellationToken cancellationToken = default)
    {
        var access = await accessGuard.AuthorizeAsync(userId, organizationId, cancellationToken: cancellationToken);
        if (access.IsFailure)
        {
            return Result<IReadOnlyList<OrganizationMemberDto>>.Failure(access.Error!.Value);
        }

        var members = await organizationRepository.ListMembersAsync(organizationId, cancellationToken);
        return Result<IReadOnlyList<OrganizationMemberDto>>.Success(members.Select(m => m.ToDto()).ToArray());
    }

    public async Task<Result<InviteMemberResponse>> InviteMemberAsync(
        Guid userId,
        Guid organizationId,
        InviteOrganizationMemberRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var access = await accessGuard.AuthorizeAsync(
            userId,
            organizationId,
            requiredPermission: OrganizationPermissions.MembersManage,
            cancellationToken: cancellationToken);

        if (access.IsFailure)
        {
            return Result<InviteMemberResponse>.Failure(access.Error!.Value);
        }

        if (!ContactNormalizer.TryNormalizeEmail(request.Email, out var email))
        {
            return Result<InviteMemberResponse>.Failure(
                AppError.Validation("invalid_email", "A valid email address is required for invitation."));
        }

        if (!Enum.TryParse<OrganizationMemberRole>(request.Role, ignoreCase: true, out var role))
        {
            return Result<InviteMemberResponse>.Failure(
                AppError.Validation("invalid_role", "Role must be Owner, Manager, or Staff."));
        }

        if (role == OrganizationMemberRole.Owner && access.Value!.Member.Role != OrganizationMemberRole.Owner)
        {
            return Result<InviteMemberResponse>.Failure(
                AppError.Forbidden("only_owner_can_invite_owner", "Only an active organization Owner can invite another Owner."));
        }

        var permsResult = ValidatePermissions(request.Permissions ?? []);
        if (permsResult.IsFailure)
        {
            return Result<InviteMemberResponse>.Failure(permsResult.Error!.Value);
        }

        var existingUser = await userRepository.GetByEmailAsync(email, cancellationToken);
        if (existingUser?.Audience == UserAudience.InternalStaff)
        {
            return Result<InviteMemberResponse>.Failure(
                AppError.Conflict("staff_cannot_join_business", "Internal platform staff accounts cannot be invited as business members."));
        }

        if (await organizationRepository.ActiveOrPendingMemberExistsAsync(organizationId, existingUser?.Id, email, cancellationToken))
        {
            return Result<InviteMemberResponse>.Failure(
                AppError.Conflict("member_already_exists", "This user or email already has an active or pending membership."));
        }

        var now = clock.UtcNow;
        var rawToken = TokenHelper.GenerateSecureToken();
        var member = new OrganizationMember
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            UserId = existingUser?.Id,
            InvitedEmail = email,
            Role = role,
            Permissions = role == OrganizationMemberRole.Owner ? OrganizationPermissions.All.ToArray() : permsResult.Value!,
            Status = OrganizationMemberStatus.Invited,
            InviteTokenHash = TokenHelper.HashToken(rawToken),
            InviteExpiresAt = now.Add(InviteLifetime),
            CreatedAt = now
        };

        organizationRepository.AddMember(member);
        var org = access.Value!.Organization;
        emailSender.Enqueue(
            email,
            $"Invitation to join {org.LegalNameEn} on MIDTP",
            $"You have been invited as {role} to {org.LegalNameEn}. Use invitation token: {rawToken}");
        auditService.Record(userId, "organization.member_invited", "Organization", organizationId.ToString("D"), details: new { Email = email, Role = role.ToString() });
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<InviteMemberResponse>.Success(new InviteMemberResponse(member.ToDto(), rawToken));
    }

    public async Task<Result<MutationResultDto>> UpdateMemberAsync(
        Guid userId,
        Guid organizationId,
        Guid memberId,
        UpdateOrganizationMemberRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var access = await accessGuard.AuthorizeAsync(
            userId,
            organizationId,
            requiredPermission: OrganizationPermissions.MembersManage,
            cancellationToken: cancellationToken);

        if (access.IsFailure)
        {
            return Result<MutationResultDto>.Failure(access.Error!.Value);
        }

        var target = await organizationRepository.GetMemberByIdAsync(organizationId, memberId, cancellationToken);
        if (target is null)
        {
            return Result<MutationResultDto>.Failure(
                AppError.NotFound("member_not_found", "Organization member was not found."));
        }

        if (target.UserId == userId)
        {
            return Result<MutationResultDto>.Failure(
                AppError.Forbidden("self_member_edit_forbidden", "You cannot modify or revoke your own membership."));
        }

        if (target.Role == OrganizationMemberRole.Owner && access.Value!.Member.Role != OrganizationMemberRole.Owner)
        {
            return Result<MutationResultDto>.Failure(
                AppError.Forbidden("owner_protected", "Only an Owner can modify another Owner's membership."));
        }

        if (!string.IsNullOrWhiteSpace(request.Role))
        {
            if (!Enum.TryParse<OrganizationMemberRole>(request.Role, ignoreCase: true, out var parsedRole))
            {
                return Result<MutationResultDto>.Failure(
                    AppError.Validation("invalid_role", "Role must be Owner, Manager, or Staff."));
            }

            if (parsedRole == OrganizationMemberRole.Owner && access.Value!.Member.Role != OrganizationMemberRole.Owner)
            {
                return Result<MutationResultDto>.Failure(
                    AppError.Forbidden("only_owner_can_promote_owner", "Only an Owner can assign the Owner role."));
            }

            target.Role = parsedRole;
        }

        if (request.Permissions is not null)
        {
            var permsResult = ValidatePermissions(request.Permissions);
            if (permsResult.IsFailure)
            {
                return Result<MutationResultDto>.Failure(permsResult.Error!.Value);
            }
            target.Permissions = permsResult.Value!;
        }

        if (!string.IsNullOrWhiteSpace(request.Status))
        {
            if (!Enum.TryParse<OrganizationMemberStatus>(request.Status, ignoreCase: true, out var parsedStatus) ||
                parsedStatus == OrganizationMemberStatus.Invited)
            {
                return Result<MutationResultDto>.Failure(
                    AppError.Validation("invalid_member_status", "Status must be Active or Revoked."));
            }
            target.Status = parsedStatus;
        }

        organizationRepository.UpdateMember(target);
        auditService.Record(userId, "organization.member_updated", "Organization", organizationId.ToString("D"), details: new { MemberId = memberId, Role = target.Role.ToString(), Status = target.Status.ToString() });
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<MutationResultDto>.Success(new MutationResultDto(target.Id, target.Status.ToString()));
    }

    public async Task<Result<IReadOnlyList<PendingInvitationDto>>> ListMyPendingInvitationsAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await userRepository.GetByIdAsync(userId, cancellationToken);
        if (user is null || string.IsNullOrWhiteSpace(user.Email))
        {
            return Result<IReadOnlyList<PendingInvitationDto>>.Success([]);
        }

        var invites = await organizationRepository.ListPendingInvitationsForEmailAsync(
            user.Email,
            clock.UtcNow,
            cancellationToken);

        var dtos = invites
            .Where(i => i.Organization is not null && i.InviteExpiresAt.HasValue)
            .Select(i => new PendingInvitationDto(
                InvitationId: i.Id,
                OrganizationId: i.OrganizationId,
                OrganizationNameEn: i.Organization!.LegalNameEn,
                OrganizationNameMy: i.Organization.LegalNameMy,
                Category: i.Organization.Category.ToString(),
                Role: i.Role.ToString(),
                Permissions: i.Permissions,
                ExpiresAt: i.InviteExpiresAt!.Value))
            .ToArray();

        return Result<IReadOnlyList<PendingInvitationDto>>.Success(dtos);
    }

    public async Task<Result<MutationResultDto>> AcceptInvitationAsync(
        Guid userId,
        string rawInvitationToken,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(rawInvitationToken))
        {
            return Result<MutationResultDto>.Failure(
                AppError.Validation("missing_token", "Invitation token is required."));
        }

        var user = await userRepository.GetByIdAsync(userId, cancellationToken);
        if (user is null)
        {
            return Result<MutationResultDto>.Failure(
                AppError.NotFound("user_not_found", "User account was not found."));
        }

        if (user.Audience == UserAudience.InternalStaff)
        {
            return Result<MutationResultDto>.Failure(
                AppError.Forbidden("staff_cannot_join_business", "Internal platform staff cannot accept business invitations."));
        }

        var tokenHash = TokenHelper.HashToken(rawInvitationToken);
        var invite = await organizationRepository.GetPendingInvitationByTokenHashAsync(tokenHash, clock.UtcNow, cancellationToken);
        if (invite is null)
        {
            return Result<MutationResultDto>.Failure(
                AppError.NotFound("invitation_invalid", "Invitation token is invalid, expired, or already used."));
        }

        if (!string.IsNullOrWhiteSpace(invite.InvitedEmail) &&
            !string.Equals(invite.InvitedEmail, user.Email, StringComparison.OrdinalIgnoreCase))
        {
            return Result<MutationResultDto>.Failure(
                AppError.Forbidden("invitation_email_mismatch", "This invitation was issued to a different email address."));
        }

        invite.UserId = user.Id;
        invite.Status = OrganizationMemberStatus.Active;
        invite.InviteTokenHash = null;
        invite.InviteExpiresAt = null;
        organizationRepository.UpdateMember(invite);

        if (user.Audience == UserAudience.PublicUser)
        {
            user.Audience = UserAudience.OrganizationUser;
            userRepository.Update(user);
        }

        auditService.Record(user.Id, "organization.invitation_accepted", "Organization", invite.OrganizationId.ToString("D"), actorEmail: user.Email);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<MutationResultDto>.Success(new MutationResultDto(invite.Id, invite.Status.ToString()));
    }

    private static Result<string[]> ValidatePermissions(IReadOnlyList<string> permissions)
    {
        var distinct = permissions
            .Where(p => !string.IsNullOrWhiteSpace(p))
            .Select(p => p.Trim())
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .ToArray();

        foreach (var code in distinct)
        {
            if (!OrganizationPermissions.IsValid(code))
            {
                return Result<string[]>.Failure(
                    AppError.Validation("unknown_organization_permission", $"Unknown organization permission '{code}'."));
            }
        }

        return Result<string[]>.Success(distinct);
    }

    private static string? TrimOrNull(string? input) =>
        string.IsNullOrWhiteSpace(input) ? null : input.Trim();
}
