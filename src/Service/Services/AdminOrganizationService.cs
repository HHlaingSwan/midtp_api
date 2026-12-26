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

public sealed class AdminOrganizationService(
    IOrganizationRepository organizationRepository,
    IUserRepository userRepository,
    IPasswordHasher passwordHasher,
    IEmailSender emailSender,
    IAuditService auditService,
    ICurrentUser currentUser,
    IUnitOfWork unitOfWork,
    IClock clock) : IAdminOrganizationService
{
    private static readonly TimeSpan InviteLifetime = TimeSpan.FromDays(7);
    public async Task<Result<PagedResponse<OrganizationDto>>> ListOrganizationsAsync(
        string? category,
        string? status,
        Guid? regionId,
        string? search,
        PaginationParams pagination,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pagination);

        StakeholderCategory? parsedCategory = null;
        if (!string.IsNullOrWhiteSpace(category))
        {
            if (!Enum.TryParse<StakeholderCategory>(category, ignoreCase: true, out var cat))
            {
                return Result<PagedResponse<OrganizationDto>>.Failure(
                    AppError.Validation("invalid_category", "Unknown stakeholder category."));
            }
            parsedCategory = cat;
        }

        OrganizationStatus? parsedStatus = null;
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Enum.TryParse<OrganizationStatus>(status, ignoreCase: true, out var st))
            {
                return Result<PagedResponse<OrganizationDto>>.Failure(
                    AppError.Validation("invalid_status", "Status must be PendingVerification, Verified, or Suspended."));
            }
            parsedStatus = st;
        }

        var (items, totalCount) = await organizationRepository.ListAdminAsync(
            parsedCategory,
            parsedStatus,
            regionId,
            search?.Trim(),
            pagination.Offset,
            pagination.PageSize,
            cancellationToken);

        var dtos = items.Select(o => o.ToDto()).ToArray();
        return Result<PagedResponse<OrganizationDto>>.Success(
            new PagedResponse<OrganizationDto>(dtos, totalCount, pagination.Page, pagination.PageSize));
    }

    public async Task<Result<OrganizationDto>> GetOrganizationByIdAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default)
    {
        var org = await organizationRepository.GetByIdAsync(organizationId, cancellationToken);
        return org is null
            ? Result<OrganizationDto>.Failure(AppError.NotFound("organization_not_found", "Organization was not found."))
            : Result<OrganizationDto>.Success(org.ToDto());
    }

    public async Task<Result<OrganizationDto>> CreateOrganizationAsync(
        ICurrentUser actor,
        CreateAdminOrganizationRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(request);

        if (!Enum.TryParse<StakeholderCategory>(request.Category, ignoreCase: true, out var category))
        {
            return Result<OrganizationDto>.Failure(
                AppError.Validation("invalid_category", "A valid stakeholder category is required."));
        }

        if (string.IsNullOrWhiteSpace(request.LegalNameEn) || string.IsNullOrWhiteSpace(request.LegalNameMy))
        {
            return Result<OrganizationDto>.Failure(
                AppError.Validation("missing_legal_names", "Both English and Myanmar legal business names are required."));
        }

        if (string.IsNullOrWhiteSpace(request.LicenseNumber))
        {
            return Result<OrganizationDto>.Failure(
                AppError.Validation("missing_license_number", "License number is required."));
        }

        var now = clock.UtcNow;
        if (request.YearEstablished is null || request.YearEstablished < 1800 || request.YearEstablished > now.Year + 1)
        {
            return Result<OrganizationDto>.Failure(
                AppError.Validation("invalid_year_established", $"A valid year established between 1800 and {now.Year + 1} is required."));
        }

        if (request.RegionId is null || request.TownshipId is null)
        {
            return Result<OrganizationDto>.Failure(
                AppError.Validation("missing_location", "State/Region and Township are required."));
        }

        if (string.IsNullOrWhiteSpace(request.OwnerEmail))
        {
            return Result<OrganizationDto>.Failure(
                AppError.Validation("missing_owner_email", "Business owner email is required."));
        }

        if (string.IsNullOrWhiteSpace(request.OwnerDisplayName))
        {
            return Result<OrganizationDto>.Failure(
                AppError.Validation("missing_owner_name", "Business owner name is required."));
        }

        User? ownerUser = null;

        if (!string.IsNullOrWhiteSpace(request.OwnerEmail))
        {
            if (!ContactNormalizer.TryNormalizeEmail(request.OwnerEmail, out var ownerEmail))
            {
                return Result<OrganizationDto>.Failure(
                    AppError.Validation("invalid_owner_email", "Owner email is not valid."));
            }

            ownerUser = await userRepository.GetByEmailAsync(ownerEmail, cancellationToken);
            if (ownerUser is not null)
            {
                if (ownerUser.Audience == UserAudience.InternalStaff)
                {
                    return Result<OrganizationDto>.Failure(
                        AppError.Conflict("staff_cannot_own_business", "Internal staff accounts cannot be assigned as business owners."));
                }

                if (ownerUser.Audience == UserAudience.PublicUser)
                {
                    ownerUser.Audience = UserAudience.OrganizationUser;
                    userRepository.Update(ownerUser);
                }
            }
            else
            {
                if (string.IsNullOrEmpty(request.OwnerPassword) || request.OwnerPassword.Length < AuthService.MinPasswordLength)
                {
                    return Result<OrganizationDto>.Failure(
                        AppError.Validation("owner_password_required", $"owner_password of at least {AuthService.MinPasswordLength} characters is required when creating a new owner account."));
                }

                ownerUser = new User
                {
                    Id = Guid.NewGuid(),
                    Email = ownerEmail,
                    PasswordHash = passwordHasher.Hash(request.OwnerPassword),
                    DisplayName = TrimOrNull(request.OwnerDisplayName) ?? request.LegalNameEn.Trim(),
                    Audience = UserAudience.OrganizationUser,
                    Status = UserStatus.Active,
                    EmailVerified = true,
                    Locale = "en",
                    CreatedAt = now
                };
                userRepository.Add(ownerUser);
            }
        }

        var org = new Organization
        {
            Id = Guid.NewGuid(),
            Category = category,
            Status = request.VerifyImmediately ? OrganizationStatus.Verified : OrganizationStatus.PendingVerification,
            LegalNameEn = request.LegalNameEn.Trim(),
            LegalNameMy = request.LegalNameMy.Trim(),
            DisplayNameEn = TrimOrNull(request.DisplayNameEn),
            DisplayNameMy = TrimOrNull(request.DisplayNameMy),
            YearEstablished = request.YearEstablished,
            RegionId = request.RegionId,
            TownshipId = request.TownshipId,
            AddressEn = TrimOrNull(request.AddressEn),
            AddressMy = TrimOrNull(request.AddressMy),
            Phone = TrimOrNull(request.Phone),
            Email = TrimOrNull(request.Email),
            Website = TrimOrNull(request.Website),
            LicenseNumber = TrimOrNull(request.LicenseNumber),
            CreatedByUserId = actor.UserId,
            ApprovedByUserId = request.VerifyImmediately ? actor.UserId : null,
            ApprovedAt = request.VerifyImmediately ? now : null,
            CreatedAt = now
        };

        organizationRepository.Add(org);

        if (ownerUser is not null)
        {
            organizationRepository.AddMember(new OrganizationMember
            {
                Id = Guid.NewGuid(),
                OrganizationId = org.Id,
                UserId = ownerUser.Id,
                InvitedEmail = ownerUser.Email,
                Role = OrganizationMemberRole.Owner,
                Permissions = OrganizationPermissions.All.ToArray(),
                Status = OrganizationMemberStatus.Active,
                CreatedAt = now
            });
        }

        auditService.Record(actor.UserId, "organization.created", "Organization", org.Id.ToString("D"), details: new { Category = org.Category.ToString(), Status = org.Status.ToString() });
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<OrganizationDto>.Success(org.ToDto());
    }

    public async Task<Result<OrganizationDto>> UpdateOrganizationAsync(
        Guid organizationId,
        UpdateAdminOrganizationRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.LegalNameEn) || string.IsNullOrWhiteSpace(request.LegalNameMy))
        {
            return Result<OrganizationDto>.Failure(
                AppError.Validation("missing_legal_names", "Both legal_name_en and legal_name_my are required."));
        }

        var org = await organizationRepository.GetByIdAsync(organizationId, cancellationToken);
        if (org is null)
        {
            return Result<OrganizationDto>.Failure(
                AppError.NotFound("organization_not_found", "Organization was not found."));
        }

        if (ConcurrencyGuard.Check(org, request.ExpectedVersion) is { } conflict)
        {
            return Result<OrganizationDto>.Failure(conflict);
        }

        org.LegalNameEn = request.LegalNameEn.Trim();
        org.LegalNameMy = request.LegalNameMy.Trim();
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
        org.LicenseNumber = TrimOrNull(request.LicenseNumber);
        org.ManualBookingEnabled = request.ManualBookingEnabled;

        organizationRepository.Update(org);
        auditService.Record(currentUser.UserId, "organization.updated", "Organization", org.Id.ToString("D"));
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<OrganizationDto>.Success(org.ToDto());
    }

    public async Task<Result<OrganizationDto>> UpdateStatusAsync(
        ICurrentUser actor,
        Guid organizationId,
        UpdateOrganizationStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(request);

        if (!Enum.TryParse<OrganizationStatus>(request.Status, ignoreCase: true, out var status))
        {
            return Result<OrganizationDto>.Failure(
                AppError.Validation("invalid_status", "Status must be PendingVerification, Verified, or Suspended."));
        }

        var org = await organizationRepository.GetByIdAsync(organizationId, cancellationToken);
        if (org is null)
        {
            return Result<OrganizationDto>.Failure(
                AppError.NotFound("organization_not_found", "Organization was not found."));
        }

        if (ConcurrencyGuard.Check(org, request.ExpectedVersion) is { } conflict)
        {
            return Result<OrganizationDto>.Failure(conflict);
        }

        if (status == OrganizationStatus.Verified && org.CreatedByUserId == actor.UserId && !actor.IsSuperAdmin)
        {
            return Result<OrganizationDto>.Failure(
                AppError.Forbidden("self_verification_forbidden", "The staff account that created an organization cannot self-verify it."));
        }

        org.Status = status;
        if (status == OrganizationStatus.Verified && org.ApprovedAt is null)
        {
            org.ApprovedByUserId = actor.UserId;
            org.ApprovedAt = clock.UtcNow;
        }

        organizationRepository.Update(org);
        auditService.Record(actor.UserId, "organization.status_updated", "Organization", org.Id.ToString("D"), details: new { Status = org.Status.ToString() });
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<OrganizationDto>.Success(org.ToDto());
    }

    public async Task<Result<OrganizationDto>> ChangeCategoryAsync(
        Guid organizationId,
        ChangeOrganizationCategoryRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!Enum.TryParse<StakeholderCategory>(request.Category, ignoreCase: true, out var newCategory))
        {
            return Result<OrganizationDto>.Failure(
                AppError.Validation("invalid_category", "A valid stakeholder category is required."));
        }

        var org = await organizationRepository.GetByIdAsync(organizationId, cancellationToken);
        if (org is null)
        {
            return Result<OrganizationDto>.Failure(
                AppError.NotFound("organization_not_found", "Organization was not found."));
        }

        if (ConcurrencyGuard.Check(org, request.ExpectedVersion) is { } conflict)
        {
            return Result<OrganizationDto>.Failure(conflict);
        }

        if (org.Category == newCategory)
        {
            return Result<OrganizationDto>.Success(org.ToDto());
        }

        if (await organizationRepository.HasAnyCatalogListingsAsync(organizationId, cancellationToken))
        {
            return Result<OrganizationDto>.Failure(
                AppError.Conflict(
                    "category_change_blocked",
                    "Cannot change organization category because catalog listings already exist under its current category."));
        }

        org.Category = newCategory;
        organizationRepository.Update(org);
        auditService.Record(currentUser.UserId, "organization.category_changed", "Organization", org.Id.ToString("D"), details: new { Category = newCategory.ToString() });
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<OrganizationDto>.Success(org.ToDto());
    }

    public async Task<Result<IReadOnlyList<OrganizationMemberDto>>> ListMembersAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default)
    {
        var org = await organizationRepository.GetByIdAsync(organizationId, cancellationToken);
        if (org is null)
        {
            return Result<IReadOnlyList<OrganizationMemberDto>>.Failure(
                AppError.NotFound("organization_not_found", "Organization was not found."));
        }

        var members = await organizationRepository.ListMembersAsync(organizationId, cancellationToken);
        return Result<IReadOnlyList<OrganizationMemberDto>>.Success(members.Select(m => m.ToDto()).ToArray());
    }

    public async Task<Result<InviteMemberResponse>> InviteMemberAsync(
        Guid organizationId,
        InviteOrganizationMemberRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var org = await organizationRepository.GetByIdAsync(organizationId, cancellationToken);
        if (org is null)
        {
            return Result<InviteMemberResponse>.Failure(
                AppError.NotFound("organization_not_found", "Organization was not found."));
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

        var permsResult = ValidateMemberPermissions(request.Permissions ?? []);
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
        emailSender.Enqueue(
            email,
            $"Invitation to join {org.LegalNameEn} on MIDTP",
            $"You have been invited as {role} to {org.LegalNameEn}. Use invitation token: {rawToken}");
        auditService.Record(currentUser.UserId, "organization.member_invited", "Organization", org.Id.ToString("D"), details: new { Email = email, Role = role.ToString() });
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<InviteMemberResponse>.Success(new InviteMemberResponse(member.ToDto(), rawToken));
    }

    public async Task<Result<OrganizationMemberDto>> UpdateMemberAsync(
        Guid organizationId,
        Guid memberId,
        UpdateOrganizationMemberRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var target = await organizationRepository.GetMemberByIdAsync(organizationId, memberId, cancellationToken);
        if (target is null)
        {
            return Result<OrganizationMemberDto>.Failure(
                AppError.NotFound("member_not_found", "Organization member was not found."));
        }

        if (!string.IsNullOrWhiteSpace(request.Role))
        {
            if (!Enum.TryParse<OrganizationMemberRole>(request.Role, ignoreCase: true, out var parsedRole))
            {
                return Result<OrganizationMemberDto>.Failure(
                    AppError.Validation("invalid_role", "Role must be Owner, Manager, or Staff."));
            }
            target.Role = parsedRole;
        }

        if (request.Permissions is not null)
        {
            var permsResult = ValidateMemberPermissions(request.Permissions);
            if (permsResult.IsFailure)
            {
                return Result<OrganizationMemberDto>.Failure(permsResult.Error!.Value);
            }
            target.Permissions = permsResult.Value!;
        }

        if (!string.IsNullOrWhiteSpace(request.Status))
        {
            if (!Enum.TryParse<OrganizationMemberStatus>(request.Status, ignoreCase: true, out var parsedStatus) ||
                parsedStatus == OrganizationMemberStatus.Invited)
            {
                return Result<OrganizationMemberDto>.Failure(
                    AppError.Validation("invalid_member_status", "Status must be Active or Revoked."));
            }
            target.Status = parsedStatus;
        }

        organizationRepository.UpdateMember(target);
        auditService.Record(currentUser.UserId, "organization.member_updated", "Organization", organizationId.ToString("D"), details: new { MemberId = memberId, Status = target.Status.ToString(), Role = target.Role.ToString() });
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<OrganizationMemberDto>.Success(target.ToDto());
    }

    private static Result<string[]> ValidateMemberPermissions(IReadOnlyList<string> rawPermissions)
    {
        var normalized = new HashSet<string>(StringComparer.Ordinal);
        foreach (var raw in rawPermissions)
        {
            var trimmed = raw?.Trim();
            if (string.IsNullOrEmpty(trimmed))
            {
                continue;
            }

            if (!OrganizationPermissions.IsValid(trimmed))
            {
                return Result<string[]>.Failure(
                    AppError.Validation("invalid_member_permission", $"Unknown organization permission '{trimmed}'."));
            }

            normalized.Add(trimmed);
        }

        return Result<string[]>.Success(normalized.OrderBy(p => p, StringComparer.Ordinal).ToArray());
    }

    private static string? TrimOrNull(string? input) =>
        string.IsNullOrWhiteSpace(input) ? null : input.Trim();
}
