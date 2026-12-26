using Idtp.Entity.Entities;

namespace Idtp.Service.Interfaces.Repositories;

public interface IRoleRepository
{
    Task<IReadOnlyList<Permission>> ListPermissionsAsync(
        string? scope = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Role>> ListRolesAsync(
        string? scope = null,
        CancellationToken cancellationToken = default);

    Task<Role?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Role>> GetByIdsAsync(
        IReadOnlyList<Guid> ids,
        CancellationToken cancellationToken = default);

    Task<bool> CodeExistsAsync(
        string normalizedCode,
        Guid? excludeRoleId = null,
        CancellationToken cancellationToken = default);

    Task ReplaceRolePermissionsAsync(
        Guid roleId,
        IReadOnlyList<string> permissionCodes,
        CancellationToken cancellationToken = default);

    Task ReplaceUserRolesAsync(
        Guid userId,
        IReadOnlyList<Guid> roleIds,
        Guid? assignedByUserId,
        DateTimeOffset now,
        CancellationToken cancellationToken = default);

    void Add(Role role);
    void Update(Role role);
    void Remove(Role role);
}
