using System.Text.RegularExpressions;
using Idtp.Entity.Common;
using Idtp.Entity.Entities;
using Idtp.Entity.Enums;
using Idtp.Service.Common.Interfaces;
using Idtp.Service.Common.Models;
using Idtp.Service.Dtos.AdminUsers;
using Idtp.Service.Interfaces.Repositories;
using Idtp.Service.Interfaces.Services;

namespace Idtp.Service.Services;

public sealed partial class RoleService(
    IRoleRepository roleRepository,
    IAuditService auditService,
    IUnitOfWork unitOfWork,
    IClock clock) : IRoleService
{
    public async Task<Result<IReadOnlyList<PermissionDto>>> ListPermissionsAsync(
        string? scope = null,
        CancellationToken cancellationToken = default)
    {
        var items = await roleRepository.ListPermissionsAsync(scope, cancellationToken);
        var dtos = items
            .Select(p => new PermissionDto(
                p.Code,
                p.Scope,
                p.NameEn,
                p.NameMy,
                p.DescriptionEn,
                p.DescriptionMy,
                p.SortOrder))
            .ToArray();

        return Result<IReadOnlyList<PermissionDto>>.Success(dtos);
    }

    public async Task<Result<IReadOnlyList<RoleDto>>> ListRolesAsync(
        string? scope = null,
        CancellationToken cancellationToken = default)
    {
        var roles = await roleRepository.ListRolesAsync(scope, cancellationToken);
        return Result<IReadOnlyList<RoleDto>>.Success(roles.Select(ToDto).ToArray());
    }

    public async Task<Result<RoleDto>> GetRoleByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var role = await roleRepository.GetByIdAsync(id, cancellationToken);
        return role is null
            ? Result<RoleDto>.Failure(AppError.NotFound("role_not_found", "Role was not found."))
            : Result<RoleDto>.Success(ToDto(role));
    }

    public async Task<Result<MutationResultDto>> CreateRoleAsync(
        ICurrentUser actor,
        CreateRoleRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(request);

        var normalizedCode = NormalizeSlug(request.Code);
        if (string.IsNullOrEmpty(normalizedCode))
        {
            return Result<MutationResultDto>.Failure(
                AppError.Validation("invalid_role_code", "Role code must contain lowercase letters, numbers, or hyphens (e.g. regional-reviewer)."));
        }

        if (string.IsNullOrWhiteSpace(request.NameEn) || string.IsNullOrWhiteSpace(request.NameMy))
        {
            return Result<MutationResultDto>.Failure(
                AppError.Validation("missing_names", "Both English (name_en) and Myanmar (name_my) role names are required."));
        }

        var validatedPerms = ValidatePlatformPermissions(actor, request.Permissions ?? []);
        if (validatedPerms.IsFailure)
        {
            return Result<MutationResultDto>.Failure(validatedPerms.Error!.Value);
        }

        if (await roleRepository.CodeExistsAsync(normalizedCode, cancellationToken: cancellationToken))
        {
            return Result<MutationResultDto>.Failure(
                AppError.Conflict("role_code_exists", $"A role with code '{normalizedCode}' already exists."));
        }

        var now = clock.UtcNow;
        var role = new Role
        {
            Id = Guid.NewGuid(),
            Code = normalizedCode,
            Scope = PermissionScopes.Platform,
            NameEn = request.NameEn.Trim(),
            NameMy = request.NameMy.Trim(),
            DescriptionEn = CatalogWorkflow.TrimOrNull(request.DescriptionEn),
            DescriptionMy = CatalogWorkflow.TrimOrNull(request.DescriptionMy),
            IsSystem = false,
            IsActive = request.IsActive,
            CreatedAt = now
        };

        foreach (var permCode in validatedPerms.Value!)
        {
            role.RolePermissions.Add(new RolePermission
            {
                RoleId = role.Id,
                PermissionCode = permCode
            });
        }

        roleRepository.Add(role);
        auditService.Record(
            actor.UserId,
            "role.created",
            "Role",
            role.Id.ToString("D"),
            details: new { role.Code, role.NameEn, Permissions = validatedPerms.Value });
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<MutationResultDto>.Success(
            new MutationResultDto(role.Id, role.IsActive ? "Active" : "Inactive", role.Version));
    }

    public async Task<Result<MutationResultDto>> UpdateRoleAsync(
        ICurrentUser actor,
        Guid id,
        UpdateRoleRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.NameEn) || string.IsNullOrWhiteSpace(request.NameMy))
        {
            return Result<MutationResultDto>.Failure(
                AppError.Validation("missing_names", "Both English (name_en) and Myanmar (name_my) role names are required."));
        }

        var role = await roleRepository.GetByIdAsync(id, cancellationToken);
        if (role is null)
        {
            return Result<MutationResultDto>.Failure(AppError.NotFound("role_not_found", "Role was not found."));
        }

        if (ConcurrencyGuard.Check(role, request.ExpectedVersion) is { } conflict)
        {
            return Result<MutationResultDto>.Failure(conflict);
        }

        var validatedPerms = ValidatePlatformPermissions(actor, request.Permissions ?? []);
        if (validatedPerms.IsFailure)
        {
            return Result<MutationResultDto>.Failure(validatedPerms.Error!.Value);
        }

        role.NameEn = request.NameEn.Trim();
        role.NameMy = request.NameMy.Trim();
        role.DescriptionEn = CatalogWorkflow.TrimOrNull(request.DescriptionEn);
        role.DescriptionMy = CatalogWorkflow.TrimOrNull(request.DescriptionMy);
        role.IsActive = request.IsActive;

        roleRepository.Update(role);
        await roleRepository.ReplaceRolePermissionsAsync(role.Id, validatedPerms.Value!, cancellationToken);

        auditService.Record(
            actor.UserId,
            "role.updated",
            "Role",
            role.Id.ToString("D"),
            details: new { role.Code, role.NameEn, role.IsActive, Permissions = validatedPerms.Value });
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<MutationResultDto>.Success(
            new MutationResultDto(role.Id, role.IsActive ? "Active" : "Inactive", role.Version));
    }

    public async Task<Result> DeleteRoleAsync(
        ICurrentUser actor,
        Guid id,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(actor);

        var role = await roleRepository.GetByIdAsync(id, cancellationToken);
        if (role is null)
        {
            return Result.Failure(AppError.NotFound("role_not_found", "Role was not found."));
        }

        if (role.IsSystem)
        {
            return Result.Failure(
                AppError.Conflict("system_role_protected", "System built-in roles cannot be deleted. You can edit their permissions or deactivate them instead."));
        }

        roleRepository.Remove(role);
        auditService.Record(
            actor.UserId,
            "role.deleted",
            "Role",
            role.Id.ToString("D"),
            details: new { role.Code, role.NameEn });
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    private static Result<string[]> ValidatePlatformPermissions(
        ICurrentUser actor,
        IReadOnlyList<string> requested)
    {
        var distinct = requested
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
                    AppError.Forbidden("permission_delegation_denied", $"You cannot include permission '{code}' that you do not hold."));
            }
        }

        return Result<string[]>.Success(distinct);
    }

    private static string NormalizeSlug(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return string.Empty;
        var slug = raw.Trim().ToLowerInvariant().Replace('_', '-').Replace(' ', '-');
        return SlugRegex().IsMatch(slug) && slug.Length <= 64 ? slug : string.Empty;
    }

    private static RoleDto ToDto(Role r) =>
        new(
            Id: r.Id,
            Code: r.Code,
            Scope: r.Scope,
            NameEn: r.NameEn,
            NameMy: r.NameMy,
            DescriptionEn: r.DescriptionEn,
            DescriptionMy: r.DescriptionMy,
            IsSystem: r.IsSystem,
            IsActive: r.IsActive,
            Permissions: r.RolePermissions
                .Select(rp => rp.PermissionCode)
                .OrderBy(c => c, StringComparer.Ordinal)
                .ToArray(),
            AssignedUsersCount: r.UserRoles.Count,
            Version: r.Version,
            CreatedAt: r.CreatedAt,
            UpdatedAt: r.UpdatedAt);

    [GeneratedRegex("^[a-z0-9]+(?:-[a-z0-9]+)*$")]
    private static partial Regex SlugRegex();
}
