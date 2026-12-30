using Idtp.Entity.Common;
using Idtp.Entity.Entities;
using Idtp.Entity.Enums;
using Idtp.Entity.ValueObjects;
using Idtp.Service.Common.Interfaces;
using Idtp.Service.Common.Models;
using Idtp.Service.Dtos;
using Idtp.Service.Dtos.AdminUsers;
using Idtp.Service.Interfaces.Repositories;
using Idtp.Service.Interfaces.Services;

namespace Idtp.Service.Services;

public sealed class AdminUserService(
    IUserRepository userRepository,
    IRoleRepository roleRepository,
    ISessionRepository sessionRepository,
    IPasswordHasher passwordHasher,
    IAuditService auditService,
    IUnitOfWork unitOfWork,
    IClock clock) : IAdminUserService
{
    public async Task<Result<PagedResponse<AdminUserSummaryDto>>> ListUsersAsync(
        string? audience,
        string? status,
        string? search,
        PaginationParams pagination,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pagination);

        UserAudience? parsedAudience = null;
        if (!string.IsNullOrWhiteSpace(audience))
        {
            if (!Enum.TryParse<UserAudience>(audience, ignoreCase: true, out var aud))
            {
                return Result<PagedResponse<AdminUserSummaryDto>>.Failure(
                    AppError.Validation("invalid_audience", "Audience must be PublicUser, OrganizationUser, or InternalStaff."));
            }
            parsedAudience = aud;
        }

        UserStatus? parsedStatus = null;
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Enum.TryParse<UserStatus>(status, ignoreCase: true, out var st))
            {
                return Result<PagedResponse<AdminUserSummaryDto>>.Failure(
                    AppError.Validation("invalid_status", "Status must be Active, PendingVerification, Locked, or Disabled."));
            }
            parsedStatus = st;
        }

        var (items, totalCount) = await userRepository.ListAsync(
            parsedAudience,
            parsedStatus,
            search?.Trim(),
            pagination.Offset,
            pagination.PageSize,
            cancellationToken);

        var dtos = items.Select(u => u.ToAdminSummaryDto()).ToList();
        return Result<PagedResponse<AdminUserSummaryDto>>.Success(
            new PagedResponse<AdminUserSummaryDto>(dtos, totalCount, pagination.Page, pagination.PageSize));
    }

    public async Task<Result<AdminUserDetailDto>> GetUserByIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await userRepository.GetByIdAsync(userId, cancellationToken);
        return user is null
            ? Result<AdminUserDetailDto>.Failure(AppError.NotFound("user_not_found", "User was not found."))
            : Result<AdminUserDetailDto>.Success(user.ToAdminDetailDto());
    }

    public async Task<Result<MutationResultDto>> CreateStaffUserAsync(
        ICurrentUser actor,
        CreateStaffUserRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(request);

        if (!ContactNormalizer.TryNormalizeEmail(request.Email, out var email))
        {
            return Result<MutationResultDto>.Failure(
                AppError.Validation("invalid_email", "A valid email address is required."));
        }

        if (string.IsNullOrEmpty(request.Password) || request.Password.Length < AuthService.MinPasswordLength)
        {
            return Result<MutationResultDto>.Failure(
                AppError.Validation("weak_password", $"Password must be at least {AuthService.MinPasswordLength} characters."));
        }

        string? phone = null;
        if (!string.IsNullOrWhiteSpace(request.Phone))
        {
            if (!ContactNormalizer.TryNormalizePhone(request.Phone, out var normalizedPhone))
            {
                return Result<MutationResultDto>.Failure(
                    AppError.Validation("invalid_phone", "Phone number must contain 7 to 15 digits."));
            }
            phone = normalizedPhone;
        }

        var locale = LocaleCode.Default.Value;
        if (!string.IsNullOrWhiteSpace(request.Locale))
        {
            if (!LocaleCode.TryParse(request.Locale, out var parsedLocale))
            {
                return Result<MutationResultDto>.Failure(
                    AppError.Validation("invalid_locale", LocaleCode.ValidationMessage));
            }
            locale = parsedLocale.Value;
        }

        var roleIds = (request.RoleIds ?? []).Distinct().ToArray();
        if (roleIds.Length == 0)
        {
            return Result<MutationResultDto>.Failure(
                AppError.Validation("roles_required", "Please assign at least one role to the staff account."));
        }

        var regionValidation = ValidateRegionAssignment(actor, request.AssignedRegionIds, request.AllRegions, out var assignedRegionIds);
        if (regionValidation.IsFailure)
        {
            return Result<MutationResultDto>.Failure(regionValidation.Error!.Value);
        }

        var categoryValidation = ValidateCategoryAssignment(
            actor,
            request.AssignedCategories,
            request.AllCategories,
            out var assignedCategories);
        if (categoryValidation.IsFailure)
        {
            return Result<MutationResultDto>.Failure(categoryValidation.Error!.Value);
        }

        var rolesCheck = await ValidateRoleAssignmentDelegationAsync(actor, roleIds, cancellationToken);
        if (rolesCheck.IsFailure)
        {
            return Result<MutationResultDto>.Failure(rolesCheck.Error!.Value);
        }

        if (await userRepository.EmailExistsAsync(email, cancellationToken: cancellationToken))
        {
            return Result<MutationResultDto>.Failure(
                AppError.Conflict("email_already_exists", "An account with this email already exists."));
        }

        if (phone is not null && await userRepository.PhoneExistsAsync(phone, cancellationToken: cancellationToken))
        {
            return Result<MutationResultDto>.Failure(
                AppError.Conflict("phone_already_exists", "An account with this phone number already exists."));
        }

        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = email,
            Phone = phone,
            PasswordHash = passwordHasher.Hash(request.Password),
            DisplayName = string.IsNullOrWhiteSpace(request.DisplayName) ? null : request.DisplayName.Trim(),
            Audience = UserAudience.InternalStaff,
            Status = UserStatus.Active,
            EmailVerified = true,
            PhoneVerified = phone is not null,
            Locale = locale,
            Permissions = [],
            AssignedRegionIds = assignedRegionIds,
            AssignedCategories = assignedCategories,
            CreatedAt = clock.UtcNow
        };

        userRepository.Add(user);
        foreach (var roleId in roleIds)
        {
            user.UserRoles.Add(new UserRole
            {
                UserId = user.Id,
                RoleId = roleId,
                AssignedByUserId = actor.UserId,
                CreatedAt = clock.UtcNow
            });
        }
        auditService.Record(
            actor.UserId,
            "user.staff_created",
            "User",
            user.Id.ToString("D"),
            details: new
            {
                user.Email,
                RoleIds = roleIds,
                AssignedRegionIds = assignedRegionIds,
                AllRegions = assignedRegionIds.Length == 0,
                AssignedCategories = assignedCategories,
                AllCategories = assignedCategories.Length == 0
            });
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<MutationResultDto>.Success(new MutationResultDto(user.Id, user.Status.ToString(), user.Version));
    }

    public async Task<Result<MutationResultDto>> UpdateUserStatusAsync(
        ICurrentUser actor,
        Guid targetUserId,
        UpdateUserStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(request);

        if (actor.UserId == targetUserId)
        {
            return Result<MutationResultDto>.Failure(
                AppError.Forbidden("self_status_change_forbidden", "You cannot lock or disable your own account."));
        }

        if (!Enum.TryParse<UserStatus>(request.Status, ignoreCase: true, out var targetStatus) ||
            targetStatus is not (UserStatus.Active or UserStatus.Locked or UserStatus.Disabled))
        {
            return Result<MutationResultDto>.Failure(
                AppError.Validation("invalid_status", "Status must be Active, Locked, or Disabled."));
        }

        var user = await userRepository.GetByIdAsync(targetUserId, cancellationToken);
        if (user is null)
        {
            return Result<MutationResultDto>.Failure(
                AppError.NotFound("user_not_found", "Target user was not found."));
        }

        if (ConcurrencyGuard.Check(user, request.ExpectedVersion) is { } conflict)
        {
            return Result<MutationResultDto>.Failure(conflict);
        }

        if (user.IsSuperAdmin)
        {
            return Result<MutationResultDto>.Failure(
                AppError.Forbidden("superadmin_protected", "Superadmin account status cannot be modified via API."));
        }

        var now = clock.UtcNow;
        if (targetStatus == UserStatus.Locked && request.LockedUntil is { } until && until <= now)
        {
            return Result<MutationResultDto>.Failure(
                AppError.Validation("invalid_lock_until", "locked_until must be a future UTC timestamp."));
        }

        user.Status = targetStatus;
        if (targetStatus == UserStatus.Active)
        {
            user.LockedUntil = null;
            user.FailedLoginCount = 0;
        }
        else if (targetStatus == UserStatus.Locked)
        {
            user.LockedUntil = request.LockedUntil;
        }

        userRepository.Update(user);

        if (targetStatus is UserStatus.Locked or UserStatus.Disabled)
        {
            await sessionRepository.RevokeAllForUserAsync(user.Id, now, cancellationToken: cancellationToken);
        }

        auditService.Record(actor.UserId, "user.status_updated", "User", user.Id.ToString("D"), details: new { Status = targetStatus.ToString(), user.LockedUntil });
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<MutationResultDto>.Success(new MutationResultDto(user.Id, user.Status.ToString(), user.Version));
    }

    public async Task<Result<MutationResultDto>> UpdateUserRolesAsync(
        ICurrentUser actor,
        Guid targetUserId,
        UpdateUserRolesRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(request);

        if (actor.UserId == targetUserId)
        {
            return Result<MutationResultDto>.Failure(
                AppError.Forbidden("self_role_change_forbidden", "You cannot modify your own platform roles."));
        }

        var user = await userRepository.GetByIdAsync(targetUserId, cancellationToken);
        if (user is null)
        {
            return Result<MutationResultDto>.Failure(
                AppError.NotFound("user_not_found", "Target user was not found."));
        }

        if (ConcurrencyGuard.Check(user, request.ExpectedVersion) is { } conflict)
        {
            return Result<MutationResultDto>.Failure(conflict);
        }

        if (user.IsSuperAdmin)
        {
            return Result<MutationResultDto>.Failure(
                AppError.Forbidden("superadmin_protected", "Superadmin roles cannot be modified."));
        }

        var distinctRoleIds = (request.RoleIds ?? []).Distinct().ToArray();
        if (user.Audience != UserAudience.InternalStaff && distinctRoleIds.Length > 0)
        {
            return Result<MutationResultDto>.Failure(
                AppError.Validation("audience_not_staff", "Platform roles can only be assigned to InternalStaff accounts."));
        }

        var rolesCheck = await ValidateRoleAssignmentDelegationAsync(actor, distinctRoleIds, cancellationToken);
        if (rolesCheck.IsFailure)
        {
            return Result<MutationResultDto>.Failure(rolesCheck.Error!.Value);
        }

        if (user.Permissions.Length > 0)
        {
            user.Permissions = [];
            userRepository.Update(user);
        }

        await roleRepository.ReplaceUserRolesAsync(
            user.Id,
            distinctRoleIds,
            actor.UserId,
            clock.UtcNow,
            cancellationToken);

        auditService.Record(
            actor.UserId,
            "user.roles_updated",
            "User",
            user.Id.ToString("D"),
            details: new { RoleIds = distinctRoleIds });
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<MutationResultDto>.Success(new MutationResultDto(user.Id, user.Status.ToString(), user.Version));
    }

    public async Task<Result<MutationResultDto>> UpdateUserRegionsAsync(
        ICurrentUser actor,
        Guid targetUserId,
        UpdateUserRegionsRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(request);

        var user = await userRepository.GetByIdAsync(targetUserId, cancellationToken);
        if (user is null)
        {
            return Result<MutationResultDto>.Failure(
                AppError.NotFound("user_not_found", "The requested staff account could not be found."));
        }

        if (ConcurrencyGuard.Check(user, request.ExpectedVersion) is { } conflict)
        {
            return Result<MutationResultDto>.Failure(conflict);
        }

        if (user.IsSuperAdmin)
        {
            return Result<MutationResultDto>.Failure(
                AppError.Forbidden("superadmin_protected", "Super Admin accounts always have access to all regions and cannot be restricted."));
        }

        if (user.Audience != UserAudience.InternalStaff)
        {
            return Result<MutationResultDto>.Failure(
                AppError.Validation("audience_not_staff", "Region access scope can only be configured for Internal Staff accounts."));
        }

        var regionValidation = ValidateRegionAssignment(actor, request.AssignedRegionIds, request.AllRegions, out var assignedRegionIds);
        if (regionValidation.IsFailure)
        {
            return Result<MutationResultDto>.Failure(regionValidation.Error!.Value);
        }

        user.AssignedRegionIds = assignedRegionIds;
        userRepository.Update(user);

        auditService.Record(
            actor.UserId,
            "user.regions_updated",
            "User",
            user.Id.ToString("D"),
            details: new { AssignedRegionIds = assignedRegionIds, AllRegions = assignedRegionIds.Length == 0 });
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<MutationResultDto>.Success(new MutationResultDto(user.Id, user.Status.ToString(), user.Version));
    }

    public async Task<Result<MutationResultDto>> UpdateUserCategoriesAsync(
        ICurrentUser actor,
        Guid targetUserId,
        UpdateUserCategoriesRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(request);

        var user = await userRepository.GetByIdAsync(targetUserId, cancellationToken);
        if (user is null)
        {
            return Result<MutationResultDto>.Failure(
                AppError.NotFound("user_not_found", "The requested staff account could not be found."));
        }

        if (ConcurrencyGuard.Check(user, request.ExpectedVersion) is { } conflict)
        {
            return Result<MutationResultDto>.Failure(conflict);
        }

        if (user.IsSuperAdmin)
        {
            return Result<MutationResultDto>.Failure(
                AppError.Forbidden("superadmin_protected", "Super Admin accounts always have access to all categories and cannot be restricted."));
        }

        if (user.Audience != UserAudience.InternalStaff)
        {
            return Result<MutationResultDto>.Failure(
                AppError.Validation("audience_not_staff", "Category access scope can only be configured for Internal Staff accounts."));
        }

        var categoryValidation = ValidateCategoryAssignment(
            actor,
            request.AssignedCategories,
            request.AllCategories,
            out var assignedCategories);
        if (categoryValidation.IsFailure)
        {
            return Result<MutationResultDto>.Failure(categoryValidation.Error!.Value);
        }

        user.AssignedCategories = assignedCategories;
        userRepository.Update(user);

        auditService.Record(
            actor.UserId,
            "user.categories_updated",
            "User",
            user.Id.ToString("D"),
            details: new { AssignedCategories = assignedCategories, AllCategories = assignedCategories.Length == 0 });
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<MutationResultDto>.Success(new MutationResultDto(user.Id, user.Status.ToString(), user.Version));
    }

    private static Result ValidateCategoryAssignment(
        ICurrentUser actor,
        IReadOnlyList<string>? requestedCategories,
        bool allCategories,
        out string[] normalizedCategories)
    {
        var list = new List<string>();
        foreach (var raw in requestedCategories ?? [])
        {
            var normalized = User.NormalizeCategory(raw);
            if (normalized is null)
            {
                normalizedCategories = [];
                return Result.Failure(
                    AppError.Validation("invalid_category", $"'{raw}' is not a valid tourism category."));
            }
            if (!list.Contains(normalized, StringComparer.OrdinalIgnoreCase))
            {
                list.Add(normalized);
            }
        }

        normalizedCategories = list.ToArray();

        if (allCategories)
        {
            if (!actor.IsSuperAdmin && actor.AssignedCategories.Count > 0)
            {
                return Result.Failure(
                    AppError.Forbidden(
                        "category_delegation_denied",
                        "You can only assign categories included in your own access scope. Only an unrestricted administrator can grant All Categories access."));
            }

            normalizedCategories = [];
            return Result.Success();
        }

        if (normalizedCategories.Length == 0)
        {
            return Result.Failure(
                AppError.Validation(
                    "categories_required",
                    "Please select at least one category for this staff account, or enable All Categories."));
        }

        if (!actor.IsSuperAdmin && actor.AssignedCategories.Count > 0)
        {
            var unauthorized = normalizedCategories
                .Where(c => !actor.AssignedCategories.Contains(c))
                .ToArray();
            if (unauthorized.Length > 0)
            {
                return Result.Failure(
                    AppError.Forbidden(
                        "category_delegation_denied",
                        "You cannot grant access to categories outside your own assigned category scope."));
            }
        }

        return Result.Success();
    }

    private static Result ValidateRegionAssignment(
        ICurrentUser actor,
        IReadOnlyList<Guid>? requestedRegionIds,
        bool allRegions,
        out Guid[] normalizedRegionIds)
    {
        normalizedRegionIds = (requestedRegionIds ?? [])
            .Where(id => id != Guid.Empty)
            .Distinct()
            .ToArray();

        if (allRegions)
        {
            if (!actor.IsSuperAdmin && actor.AssignedRegionIds.Count > 0)
            {
                return Result.Failure(
                    AppError.Forbidden(
                        "region_delegation_denied",
                        "You can only assign regions that are included in your own access scope. Only a national administrator can grant All Regions access."));
            }

            normalizedRegionIds = [];
            return Result.Success();
        }

        if (normalizedRegionIds.Length == 0)
        {
            return Result.Failure(
                AppError.Validation(
                    "regions_required",
                    "Please select at least one region for this staff account, or enable All Regions (National)."));
        }

        if (!actor.IsSuperAdmin && actor.AssignedRegionIds.Count > 0)
        {
            var unauthorized = normalizedRegionIds.Where(id => !actor.AssignedRegionIds.Contains(id)).ToArray();
            if (unauthorized.Length > 0)
            {
                return Result.Failure(
                    AppError.Forbidden(
                        "region_delegation_denied",
                        "You cannot grant access to regions outside your own assigned region scope."));
            }
        }

        return Result.Success();
    }

    private async Task<Result> ValidateRoleAssignmentDelegationAsync(
        ICurrentUser actor,
        IReadOnlyList<Guid> roleIds,
        CancellationToken cancellationToken)
    {
        if (roleIds.Count == 0)
        {
            return Result.Success();
        }

        var roles = await roleRepository.GetByIdsAsync(roleIds, cancellationToken);
        if (roles.Count != roleIds.Count)
        {
            return Result.Failure(
                AppError.Validation("invalid_role_id", "One or more selected roles were not found."));
        }

        if (!actor.IsSuperAdmin)
        {
            foreach (var role in roles)
            {
                foreach (var rp in role.RolePermissions)
                {
                    if (!actor.HasPermission(rp.PermissionCode))
                    {
                        return Result.Failure(
                            AppError.Forbidden(
                                "role_delegation_denied",
                                $"You cannot assign role '{role.NameEn}' because it grants permission '{rp.PermissionCode}' that you do not hold."));
                    }
                }
            }
        }

        return Result.Success();
    }
}
