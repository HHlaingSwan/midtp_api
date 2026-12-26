using Idtp.Entity.Common;
using Idtp.Service.Dtos.Geography;

namespace Idtp.Service.Interfaces.Services;

public interface IGeographyService
{
    Task<Result<IReadOnlyList<RegionNodeDto>>> ListCountriesAsync(
        string? locale,
        CancellationToken cancellationToken = default);

    Task<Result<IReadOnlyList<RegionNodeDto>>> ListRegionsAsync(
        Guid? parentId,
        Guid? countryId,
        string? level,
        string? search,
        string? locale,
        CancellationToken cancellationToken = default);

    Task<Result<RegionDetailDto>> GetRegionDetailAsync(
        Guid id,
        string? locale,
        CancellationToken cancellationToken = default);

    Task<Result<IReadOnlyList<RegionTreeNodeDto>>> GetActiveTreeAsync(
        Guid? countryId,
        string? locale,
        CancellationToken cancellationToken = default);

    Task<Result<IReadOnlyList<NationalityDto>>> ListNationalitiesAsync(
        string? locale,
        string? search,
        CancellationToken cancellationToken = default);
}
