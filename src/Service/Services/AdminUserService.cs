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

    public async Task<Result<AdminUserDetailDto>> CreateStaffUserAsync(
        ICurrentUser actor,
        CreateStaffUserRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(request);

        if (!ContactNormalizer.TryNormalizeEmail(request.Email, out var email))
        {
            return Result<AdminUserDetailDto>.Failure(
                AppError.Validation("invalid_email", "A valid email address is required."));
        }

        if (string.IsNullOrEmpty(request.Password) || request.Password.Length < AuthService.MinPasswordLength)
        {
            return Result<AdminUserDetailDto>.Failure(
                AppError.Validation("weak_password", $"Password must be at least {AuthService.MinPasswordLength} characters."));
        }

        string? phone = null;
        if (!string.IsNullOrWhiteSpace(request.Phone))
        {
            if (!ContactNormalizer.TryNormalizePhone(request.Phone, out var normalizedPhone))
            {
                return Result<AdminUserDetailDto>.Failure(
                    AppError.Validation("invalid_phone", "Phone number must contain 7 to 15 digits."));
            }
            phone = normalizedPhone;
        }

        var locale = LocaleCode.Default.Value;
        if (!string.IsNullOrWhiteSpace(request.Locale))
        {
            if (!LocaleCode.TryParse(request.Locale, out var parsedLocale))
            {
                return Result<AdminUserDetailDto>.Failure(
                    AppError.Validation("invalid_locale", LocaleCode.ValidationMessage));
            }
            locale = parsedLocale.Value;
        }

        if (request.Permissions is { Count: > 0 })
        {
            return Result<AdminUserDetailDto>.Failure(
                AppError.Validation("direct_permissions_not_allowed", "Direct user permissions are not allowed. Assign permissions by creating and assigning a role."));
        }

        var roleIds = (request.RoleIds ?? []).Distinct().ToArray();
        if (roleIds.Length == 0)
        {
            return Result<AdminUserDetailDto>.Failure(
                AppError.Validation("roles_required", "Assign at least one role to the staff account."));
        }

        var rolesCheck = await ValidateRoleAssignmentDelegationAsync(actor, roleIds, cancellationToken);
        if (rolesCheck.IsFailure)
        {
            return Result<AdminUserDetailDto>.Failure(rolesCheck.Error!.Value);
        }

        if (await userRepository.EmailExistsAsync(email, cancellationToken: cancellationToken))
        {
            return Result<AdminUserDetailDto>.Failure(
                AppError.Conflict("email_already_exists", "An account with this email already exists."));
        }

        if (phone is not null && await userRepository.PhoneExistsAsync(phone, cancellationToken: cancellationToken))
        {
            return Result<AdminUserDetailDto>.Failure(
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
        auditService.Record(actor.UserId, "user.staff_created", "User", user.Id.ToString("D"), details: new { user.Email, RoleIds = roleIds, user.Permissions });
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var reloaded = await userRepository.GetByIdAsync(user.Id, cancellationToken);
        return Result<AdminUserDetailDto>.Success((reloaded ?? user).ToAdminDetailDto());
    }

    public async Task<Result<AdminUserDetailDto>> UpdateUserStatusAsync(
        ICurrentUser actor,
        Guid targetUserId,
        UpdateUserStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(request);

        if (actor.UserId == targetUserId)
        {
            return Result<AdminUserDetailDto>.Failure(
                AppError.Forbidden("self_status_change_forbidden", "You cannot lock or disable your own account."));
        }

        if (!Enum.TryParse<UserStatus>(request.Status, ignoreCase: true, out var targetStatus) ||
            targetStatus is not (UserStatus.Active or UserStatus.Locked or UserStatus.Disabled))
        {
            return Result<AdminUserDetailDto>.Failure(
                AppError.Validation("invalid_status", "Status must be Active, Locked, or Disabled."));
        }

        var user = await userRepository.GetByIdAsync(targetUserId, cancellationToken);
        if (user is null)
        {
            return Result<AdminUserDetailDto>.Failure(
                AppError.NotFound("user_not_found", "Target user was not found."));
        }

        if (ConcurrencyGuard.Check(user, request.ExpectedVersion) is { } conflict)
        {
            return Result<AdminUserDetailDto>.Failure(conflict);
        }

        if (user.IsSuperAdmin)
        {
            return Result<AdminUserDetailDto>.Failure(
                AppError.Forbidden("superadmin_protected", "Superadmin account status cannot be modified via API."));
        }

        var now = clock.UtcNow;
        if (targetStatus == UserStatus.Locked && request.LockedUntil is { } until && until <= now)
        {
            return Result<AdminUserDetailDto>.Failure(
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
        return Result<AdminUserDetailDto>.Success(user.ToAdminDetailDto());
    }

    public async Task<Result<AdminUserDetailDto>> UpdateUserPermissionsAsync(
        ICurrentUser actor,
        Guid targetUserId,
        UpdateUserPermissionsRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(request);

        if (actor.UserId == targetUserId)
        {
            return Result<AdminUserDetailDto>.Failure(
                AppError.Forbidden("self_permission_change_forbidden", "You cannot modify your own platform permissions."));
        }

        var user = await userRepository.GetByIdAsync(targetUserId, cancellationToken);
        if (user is null)
        {
            return Result<AdminUserDetailDto>.Failure(
                AppError.NotFound("user_not_found", "Target user was not found."));
        }

        if (ConcurrencyGuard.Check(user, request.ExpectedVersion) is { } conflict)
        {
            return Result<AdminUserDetailDto>.Failure(conflict);
        }

        if (user.IsSuperAdmin)
        {
            return Result<AdminUserDetailDto>.Failure(
                AppError.Forbidden("superadmin_protected", "Superadmin permissions cannot be modified."));
        }

        if (user.Audience != UserAudience.InternalStaff && request.Permissions.Count > 0)
        {
            return Result<AdminUserDetailDto>.Failure(
                AppError.Validation("audience_not_staff", "Platform permissions can only be granted to InternalStaff accounts."));
        }

        var validated = ValidateAndCheckDelegation(actor, request.Permissions);
        if (validated.IsFailure)
        {
            return Result<AdminUserDetailDto>.Failure(validated.Error!.Value);
        }

        user.Permissions = validated.Value!;
        userRepository.Update(user);
        auditService.Record(actor.UserId, "user.permissions_updated", "User", user.Id.ToString("D"), details: new { user.Permissions });
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<AdminUserDetailDto>.Success(user.ToAdminDetailDto());
    }

    public async Task<Result<AdminUserDetailDto>> UpdateUserRolesAsync(
        ICurrentUser actor,
        Guid targetUserId,
        UpdateUserRolesRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(request);

        if (actor.UserId == targetUserId)
        {
            return Result<AdminUserDetailDto>.Failure(
                AppError.Forbidden("self_role_change_forbidden", "You cannot modify your own platform roles."));
        }

        var user = await userRepository.GetByIdAsync(targetUserId, cancellationToken);
        if (user is null)
        {
            return Result<AdminUserDetailDto>.Failure(
                AppError.NotFound("user_not_found", "Target user was not found."));
        }

        if (ConcurrencyGuard.Check(user, request.ExpectedVersion) is { } conflict)
        {
            return Result<AdminUserDetailDto>.Failure(conflict);
        }

        if (user.IsSuperAdmin)
        {
            return Result<AdminUserDetailDto>.Failure(
                AppError.Forbidden("superadmin_protected", "Superadmin roles cannot be modified."));
        }

        var distinctRoleIds = (request.RoleIds ?? []).Distinct().ToArray();
        if (user.Audience != UserAudience.InternalStaff && distinctRoleIds.Length > 0)
        {
            return Result<AdminUserDetailDto>.Failure(
                AppError.Validation("audience_not_staff", "Platform roles can only be assigned to InternalStaff accounts."));
        }

        var rolesCheck = await ValidateRoleAssignmentDelegationAsync(actor, distinctRoleIds, cancellationToken);
        if (rolesCheck.IsFailure)
        {
            return Result<AdminUserDetailDto>.Failure(rolesCheck.Error!.Value);
        }

        if (request.DirectPermissions is not null)
        {
            var directCheck = ValidateAndCheckDelegation(actor, request.DirectPermissions);
            if (directCheck.IsFailure)
            {
                return Result<AdminUserDetailDto>.Failure(directCheck.Error!.Value);
            }
            user.Permissions = directCheck.Value!;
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
            details: new { RoleIds = distinctRoleIds, DirectPermissions = user.Permissions });
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var refreshed = await userRepository.GetByIdAsync(user.Id, cancellationToken);
        return Result<AdminUserDetailDto>.Success((refreshed ?? user).ToAdminDetailDto());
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

    public IReadOnlyList<PermissionDefinitionDto> GetAvailablePermissions() =>
        PlatformPermissions.All
            .Select(p => new PermissionDefinitionDto(p.Code, p.Name, p.Description))
            .ToArray();

    private static Result<string[]> ValidateAndCheckDelegation(
        ICurrentUser actor,
        IReadOnlyList<string> requestedPermissions)
    {
        var distinct = requestedPermissions
            .Where(p => !string.IsNullOrWhiteSpace(p))
            .Select(p => p.Trim())
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .ToArray();

        foreach (var code in distinct)
        {
            if (!PlatformPermissions.IsValid(code))
            {
                return Result<string[]>.Failure(
                    AppError.Validation("unknown_permission", $"Unknown platform permission '{code}'."));
            }

            if (!actor.IsSuperAdmin && !actor.HasPermission(code))
            {
                return Result<string[]>.Failure(
                    AppError.Forbidden("permission_delegation_denied", $"You cannot grant permission '{code}' that you do not hold."));
            }
        }

        return Result<string[]>.Success(distinct);
    }
}
