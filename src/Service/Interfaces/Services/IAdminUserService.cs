using Idtp.Entity.Common;
using Idtp.Service.Common.Interfaces;
using Idtp.Service.Common.Models;
using Idtp.Service.Dtos.AdminUsers;

namespace Idtp.Service.Interfaces.Services;

public interface IAdminUserService
{
    Task<Result<PagedResponse<AdminUserSummaryDto>>> ListUsersAsync(
        string? audience,
        string? status,
        string? search,
        PaginationParams pagination,
        CancellationToken cancellationToken = default);

    Task<Result<AdminUserDetailDto>> GetUserByIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<Result<AdminUserDetailDto>> CreateStaffUserAsync(
        ICurrentUser actor,
        CreateStaffUserRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<AdminUserDetailDto>> UpdateUserStatusAsync(
        ICurrentUser actor,
        Guid targetUserId,
        UpdateUserStatusRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<AdminUserDetailDto>> UpdateUserPermissionsAsync(
        ICurrentUser actor,
        Guid targetUserId,
        UpdateUserPermissionsRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<AdminUserDetailDto>> UpdateUserRolesAsync(
        ICurrentUser actor,
        Guid targetUserId,
        UpdateUserRolesRequest request,
        CancellationToken cancellationToken = default);

    IReadOnlyList<PermissionDefinitionDto> GetAvailablePermissions();
}
