using Idtp.Entity.Common;
using Idtp.Service.Common.Interfaces;
using Idtp.Service.Common.Models;
using Idtp.Service.Dtos.Organizations;

namespace Idtp.Service.Interfaces.Services;

public interface IAdminOrganizationService
{
    Task<Result<PagedResponse<OrganizationSummaryDto>>> ListOrganizationsAsync(
        string? category,
        string? status,
        Guid? regionId,
        string? search,
        PaginationParams pagination,
        CancellationToken cancellationToken = default);

    Task<Result<OrganizationDto>> GetOrganizationByIdAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default);

    Task<Result<MutationResultDto>> CreateOrganizationAsync(
        ICurrentUser actor,
        CreateAdminOrganizationRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<MutationResultDto>> UpdateOrganizationAsync(
        Guid organizationId,
        UpdateAdminOrganizationRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<MutationResultDto>> UpdateStatusAsync(
        ICurrentUser actor,
        Guid organizationId,
        UpdateOrganizationStatusRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<MutationResultDto>> ChangeCategoryAsync(
        Guid organizationId,
        ChangeOrganizationCategoryRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<IReadOnlyList<OrganizationMemberDto>>> ListMembersAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default);
}
