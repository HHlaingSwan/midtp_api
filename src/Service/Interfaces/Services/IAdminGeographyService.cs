using Idtp.Entity.Common;
using Idtp.Service.Common.Models;
using Idtp.Service.Dtos.Geography;

namespace Idtp.Service.Interfaces.Services;

public interface IAdminGeographyService
{
    Task<Result<PagedResponse<AdminRegionDto>>> ListRegionsAsync(
        string? level,
        Guid? countryId,
        Guid? parentId,
        bool? isActive,
        string? search,
        PaginationParams pagination,
        CancellationToken cancellationToken = default);

    Task<Result<AdminRegionDto>> GetRegionByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<Result<MutationResultDto>> CreateRegionAsync(
        CreateRegionRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<MutationResultDto>> UpdateRegionAsync(
        Guid id,
        UpdateRegionRequest request,
        CancellationToken cancellationToken = default);
}
