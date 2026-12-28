using Idtp.Entity.Entities;

namespace Idtp.Service.Interfaces.Repositories;

public interface ICatalogOptionRepository
{
    Task<IReadOnlyList<CatalogOption>> ListPlatformAsync(
        string? group,
        bool includeInactive,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CatalogOption>> ListForOrganizationAsync(
        Guid? organizationId,
        string? group,
        CancellationToken cancellationToken = default);

    Task<CatalogOption?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<bool> ExistsAsync(
        string group,
        string code,
        Guid? organizationId,
        Guid? excludeId = null,
        CancellationToken cancellationToken = default);

    void Add(CatalogOption option);
    void Update(CatalogOption option);
    void Remove(CatalogOption option);
}
