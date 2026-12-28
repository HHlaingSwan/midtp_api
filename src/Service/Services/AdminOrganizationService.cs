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
    IHotelRepository hotelRepository,
    IUserRepository userRepository,
    IPasswordHasher passwordHasher,
    IAuditService auditService,
    ICurrentUser currentUser,
    IUnitOfWork unitOfWork,
    IClock clock) : IAdminOrganizationService
{
    public async Task<Result<PagedResponse<OrganizationSummaryDto>>> ListOrganizationsAsync(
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
                return Result<PagedResponse<OrganizationSummaryDto>>.Failure(
                    AppError.Validation("invalid_category", "Unknown stakeholder category."));
            }
            parsedCategory = cat;
        }

        OrganizationStatus? parsedStatus = null;
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Enum.TryParse<OrganizationStatus>(status, ignoreCase: true, out var st))
            {
                return Result<PagedResponse<OrganizationSummaryDto>>.Failure(
                    AppError.Validation("invalid_status", "Status must be PendingVerification, Verified, or Suspended."));
            }
            parsedStatus = st;
        }

        var (items, totalCount) = await organizationRepository.ListAdminSummariesAsync(
            parsedCategory,
            parsedStatus,
            regionId,
            search?.Trim(),
            pagination.Offset,
            pagination.PageSize,
            cancellationToken);

        return Result<PagedResponse<OrganizationSummaryDto>>.Success(
            new PagedResponse<OrganizationSummaryDto>(items, totalCount, pagination.Page, pagination.PageSize));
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

    public async Task<Result<MutationResultDto>> CreateOrganizationAsync(
        ICurrentUser actor,
        CreateAdminOrganizationRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(request);

        if (!Enum.TryParse<StakeholderCategory>(request.Category, ignoreCase: true, out var category))
        {
            return Result<MutationResultDto>.Failure(
                AppError.Validation("invalid_category", "A valid stakeholder category is required."));
        }

        if (string.IsNullOrWhiteSpace(request.LegalNameEn) || string.IsNullOrWhiteSpace(request.LegalNameMy))
        {
            return Result<MutationResultDto>.Failure(
                AppError.Validation("missing_legal_names", "Both English and Myanmar legal business names are required."));
        }

        if (string.IsNullOrWhiteSpace(request.LicenseNumber))
        {
            return Result<MutationResultDto>.Failure(
                AppError.Validation("missing_license_number", "License number is required."));
        }

        var now = clock.UtcNow;
        if (request.YearEstablished < 1800 || request.YearEstablished > now.Year + 1)
        {
            return Result<MutationResultDto>.Failure(
                AppError.Validation("invalid_year_established", $"A valid year established between 1800 and {now.Year + 1} is required."));
        }

        if (string.IsNullOrWhiteSpace(request.OwnerEmail))
        {
            return Result<MutationResultDto>.Failure(
                AppError.Validation("missing_owner_email", "Business owner email is required."));
        }

        if (string.IsNullOrWhiteSpace(request.OwnerDisplayName))
        {
            return Result<MutationResultDto>.Failure(
                AppError.Validation("missing_owner_name", "Business owner name is required."));
        }

        if (!ContactNormalizer.TryNormalizeEmail(request.OwnerEmail, out var ownerEmail))
        {
            return Result<MutationResultDto>.Failure(
                AppError.Validation("invalid_owner_email", "Owner email is not valid."));
        }

        var ownerUser = await userRepository.GetByEmailAsync(ownerEmail, cancellationToken);
        if (ownerUser is not null)
        {
            if (ownerUser.Audience == UserAudience.InternalStaff)
            {
                return Result<MutationResultDto>.Failure(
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
                return Result<MutationResultDto>.Failure(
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

        var org = new Organization
        {
            Id = Guid.NewGuid(),
            Category = category,
            Status = request.VerifyImmediately ? OrganizationStatus.Verified : OrganizationStatus.PendingVerification,
            LegalNameEn = request.LegalNameEn.Trim(),
            LegalNameMy = request.LegalNameMy.Trim(),
            YearEstablished = request.YearEstablished,
            RegionId = request.RegionId,
            TownshipId = request.TownshipId,
            LicenseNumber = request.LicenseNumber.Trim(),
            CreatedByUserId = actor.UserId,
            ApprovedByUserId = request.VerifyImmediately ? actor.UserId : null,
            ApprovedAt = request.VerifyImmediately ? now : null,
            CreatedAt = now
        };

        organizationRepository.Add(org);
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

        // 1 Business Account = 1 Property: auto-provision the single initial draft Property for Accommodation orgs
        if (category == StakeholderCategory.Accommodation)
        {
            hotelRepository.AddProperty(new Property
            {
                Id = Guid.NewGuid(),
                OrganizationId = org.Id,
                RegionId = org.RegionId,
                TownshipId = org.TownshipId,
                Status = ListingStatus.Draft,
                PropertyType = AccommodationType.Hotel,
                NameEn = org.LegalNameEn,
                NameMy = org.LegalNameMy,
                BuiltYear = org.YearEstablished,
                LicenseNumber = org.LicenseNumber,
                CreatedAt = now
            });
        }

        auditService.Record(actor.UserId, "organization.created", "Organization", org.Id.ToString("D"), details: new { Category = org.Category.ToString(), Status = org.Status.ToString() });
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<MutationResultDto>.Success(new MutationResultDto(org.Id, org.Status.ToString(), org.Version));
    }

    public async Task<Result<MutationResultDto>> UpdateOrganizationAsync(
        Guid organizationId,
        UpdateAdminOrganizationRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.LegalNameEn) || string.IsNullOrWhiteSpace(request.LegalNameMy))
        {
            return Result<MutationResultDto>.Failure(
                AppError.Validation("missing_legal_names", "Both legal_name_en and legal_name_my are required."));
        }

        var org = await organizationRepository.GetByIdAsync(organizationId, cancellationToken);
        if (org is null)
        {
            return Result<MutationResultDto>.Failure(
                AppError.NotFound("organization_not_found", "Organization was not found."));
        }

        if (ConcurrencyGuard.Check(org, request.ExpectedVersion) is { } conflict)
        {
            return Result<MutationResultDto>.Failure(conflict);
        }

        // Platform admins update official registration metadata only.
        // Storefront profile fields (display name, contact info, address, website, booking toggle)
        // are managed solely by the business owner in the Provider Portal.
        org.LegalNameEn = request.LegalNameEn.Trim();
        org.LegalNameMy = request.LegalNameMy.Trim();
        org.YearEstablished = request.YearEstablished;
        org.RegionId = request.RegionId;
        org.TownshipId = request.TownshipId;
        org.LicenseNumber = TrimOrNull(request.LicenseNumber);

        organizationRepository.Update(org);

        // Keep the single Accommodation property's official registration location synced with the Business Account
        if (org.Category == StakeholderCategory.Accommodation)
        {
            var props = await hotelRepository.ListByOrganizationAsync(org.Id, cancellationToken);
            foreach (var prop in props)
            {
                prop.RegionId = org.RegionId ?? prop.RegionId;
                prop.TownshipId = org.TownshipId ?? prop.TownshipId;
                if (!string.IsNullOrWhiteSpace(org.LicenseNumber) && string.IsNullOrWhiteSpace(prop.LicenseNumber))
                {
                    prop.LicenseNumber = org.LicenseNumber;
                }
                hotelRepository.UpdateProperty(prop);
            }
        }

        auditService.Record(currentUser.UserId, "organization.updated", "Organization", org.Id.ToString("D"));
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<MutationResultDto>.Success(new MutationResultDto(org.Id, org.Status.ToString(), org.Version));
    }

    public async Task<Result<MutationResultDto>> UpdateStatusAsync(
        ICurrentUser actor,
        Guid organizationId,
        UpdateOrganizationStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(request);

        if (!Enum.TryParse<OrganizationStatus>(request.Status, ignoreCase: true, out var status))
        {
            return Result<MutationResultDto>.Failure(
                AppError.Validation("invalid_status", "Status must be PendingVerification, Verified, or Suspended."));
        }

        var org = await organizationRepository.GetByIdAsync(organizationId, cancellationToken);
        if (org is null)
        {
            return Result<MutationResultDto>.Failure(
                AppError.NotFound("organization_not_found", "Organization was not found."));
        }

        if (ConcurrencyGuard.Check(org, request.ExpectedVersion) is { } conflict)
        {
            return Result<MutationResultDto>.Failure(conflict);
        }

        if (status == OrganizationStatus.Verified && org.CreatedByUserId == actor.UserId && !actor.IsSuperAdmin)
        {
            return Result<MutationResultDto>.Failure(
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

        return Result<MutationResultDto>.Success(new MutationResultDto(org.Id, org.Status.ToString(), org.Version));
    }

    public async Task<Result<MutationResultDto>> ChangeCategoryAsync(
        Guid organizationId,
        ChangeOrganizationCategoryRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!Enum.TryParse<StakeholderCategory>(request.Category, ignoreCase: true, out var newCategory))
        {
            return Result<MutationResultDto>.Failure(
                AppError.Validation("invalid_category", "A valid stakeholder category is required."));
        }

        var org = await organizationRepository.GetByIdAsync(organizationId, cancellationToken);
        if (org is null)
        {
            return Result<MutationResultDto>.Failure(
                AppError.NotFound("organization_not_found", "Organization was not found."));
        }

        if (ConcurrencyGuard.Check(org, request.ExpectedVersion) is { } conflict)
        {
            return Result<MutationResultDto>.Failure(conflict);
        }

        if (org.Category == newCategory)
        {
            return Result<MutationResultDto>.Success(new MutationResultDto(org.Id, org.Status.ToString(), org.Version));
        }

        if (await organizationRepository.HasAnyCatalogListingsAsync(organizationId, cancellationToken))
        {
            return Result<MutationResultDto>.Failure(
                AppError.Conflict(
                    "category_change_blocked",
                    "Cannot change organization category because catalog listings already exist under its current category."));
        }

        org.Category = newCategory;
        organizationRepository.Update(org);
        auditService.Record(currentUser.UserId, "organization.category_changed", "Organization", org.Id.ToString("D"), details: new { Category = newCategory.ToString() });
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<MutationResultDto>.Success(new MutationResultDto(org.Id, org.Status.ToString(), org.Version));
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

    private static string? TrimOrNull(string? input) =>
        string.IsNullOrWhiteSpace(input) ? null : input.Trim();
}
