using Idtp.DBAccess.Context;
using Idtp.Entity.Entities;
using Idtp.Service.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Idtp.DBAccess.Repositories;

internal sealed class RoleRepository(AppDbContext dbContext) : IRoleRepository
{
    public async Task<IReadOnlyList<Permission>> ListPermissionsAsync(
        string? scope = null,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Permissions.AsQueryable();
        if (!string.IsNullOrWhiteSpace(scope))
        {
            query = query.Where(p => p.Scope == scope);
        }

        return await query
            .OrderBy(p => p.SortOrder)
            .ThenBy(p => p.Code)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Role>> ListRolesAsync(
        string? scope = null,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Roles
            .Include(r => r.RolePermissions)
            .Include(r => r.UserRoles)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(scope))
        {
            query = query.Where(r => r.Scope == scope);
        }

        return await query
            .OrderByDescending(r => r.IsSystem)
            .ThenBy(r => r.NameEn)
            .ToListAsync(cancellationToken);
    }

    public Task<Role?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        dbContext.Roles
            .Include(r => r.RolePermissions)
            .Include(r => r.UserRoles)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Role>> GetByIdsAsync(
        IReadOnlyList<Guid> ids,
        CancellationToken cancellationToken = default)
    {
        if (ids.Count == 0)
        {
            return [];
        }

        return await dbContext.Roles
            .Include(r => r.RolePermissions)
            .Where(r => ids.Contains(r.Id))
            .ToListAsync(cancellationToken);
    }

    public Task<bool> CodeExistsAsync(
        string normalizedCode,
        Guid? excludeRoleId = null,
        CancellationToken cancellationToken = default) =>
        dbContext.Roles.AnyAsync(
            r => r.Code == normalizedCode && (excludeRoleId == null || r.Id != excludeRoleId.Value),
            cancellationToken);

    public async Task ReplaceRolePermissionsAsync(
        Guid roleId,
        IReadOnlyList<string> permissionCodes,
        CancellationToken cancellationToken = default)
    {
        await dbContext.RolePermissions
            .Where(rp => rp.RoleId == roleId)
            .ExecuteDeleteAsync(cancellationToken);

        foreach (var code in permissionCodes)
        {
            dbContext.RolePermissions.Add(new RolePermission
            {
                RoleId = roleId,
                PermissionCode = code
            });
        }
    }

    public async Task ReplaceUserRolesAsync(
        Guid userId,
        IReadOnlyList<Guid> roleIds,
        Guid? assignedByUserId,
        DateTimeOffset now,
        CancellationToken cancellationToken = default)
    {
        await dbContext.UserRoles
            .Where(ur => ur.UserId == userId)
            .ExecuteDeleteAsync(cancellationToken);

        foreach (var roleId in roleIds.Distinct())
        {
            dbContext.UserRoles.Add(new UserRole
            {
                UserId = userId,
                RoleId = roleId,
                AssignedByUserId = assignedByUserId,
                CreatedAt = now
            });
        }
    }

    public void Add(Role role) => dbContext.Roles.Add(role);

    public void Update(Role role) => dbContext.Roles.Update(role);

    public void Remove(Role role) => dbContext.Roles.Remove(role);
}
