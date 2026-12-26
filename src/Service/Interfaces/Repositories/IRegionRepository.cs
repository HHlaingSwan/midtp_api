using Idtp.Entity.Entities;
using Idtp.Entity.Enums;

namespace Idtp.Service.Interfaces.Repositories;

public interface IRegionRepository
{
    Task<IReadOnlyList<Region>> GetAllActiveCachedAsync(CancellationToken cancellationToken = default);
    Task<Region?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Region?> GetByCodeAsync(string normalizedCode, CancellationToken cancellationToken = default);
    Task<bool> CodeExistsAsync(string normalizedCode, Guid? excludeId = null, CancellationToken cancellationToken = default);
    Task<bool> HasChildrenAsync(Guid regionId, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<Region> Items, int TotalCount)> ListAdminAsync(
        RegionLevel? level,
        Guid? countryId,
        Guid? parentId,
        bool? isActive,
        string? search,
        int offset,
        int limit,
        CancellationToken cancellationToken = default);
    void Add(Region region);
    void Update(Region region);
    void InvalidateCache();
}
