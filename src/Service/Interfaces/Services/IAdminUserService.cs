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

    Task<Result<MutationResultDto>> CreateStaffUserAsync(
        ICurrentUser actor,
        CreateStaffUserRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<MutationResultDto>> UpdateUserStatusAsync(
        ICurrentUser actor,
        Guid targetUserId,
        UpdateUserStatusRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<MutationResultDto>> UpdateUserRolesAsync(
        ICurrentUser actor,
        Guid targetUserId,
        UpdateUserRolesRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<MutationResultDto>> UpdateUserRegionsAsync(
        ICurrentUser actor,
        Guid targetUserId,
        UpdateUserRegionsRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<MutationResultDto>> UpdateUserCategoriesAsync(
        ICurrentUser actor,
        Guid targetUserId,
        UpdateUserCategoriesRequest request,
        CancellationToken cancellationToken = default);
}
