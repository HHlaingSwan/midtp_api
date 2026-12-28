using Idtp.Entity.Common;
using Idtp.Service.Common.Interfaces;
using Idtp.Service.Common.Models;
using Idtp.Service.Dtos.AdminUsers;

namespace Idtp.Service.Interfaces.Services;

public interface IRoleService
{
    Task<Result<IReadOnlyList<PermissionDto>>> ListPermissionsAsync(
        string? scope = null,
        CancellationToken cancellationToken = default);

    Task<Result<IReadOnlyList<RoleDto>>> ListRolesAsync(
        string? scope = null,
        CancellationToken cancellationToken = default);

    Task<Result<RoleDto>> GetRoleByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<Result<MutationResultDto>> CreateRoleAsync(
        ICurrentUser actor,
        CreateRoleRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<MutationResultDto>> UpdateRoleAsync(
        ICurrentUser actor,
        Guid id,
        UpdateRoleRequest request,
        CancellationToken cancellationToken = default);

    Task<Result> DeleteRoleAsync(
        ICurrentUser actor,
        Guid id,
        CancellationToken cancellationToken = default);
}
