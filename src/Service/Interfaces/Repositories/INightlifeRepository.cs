using Idtp.Entity.Entities;

namespace Idtp.Service.Interfaces.Repositories;

public interface INightlifeRepository
{
    Task<NightlifeListing?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<NightlifeListing>> ListByOrganizationAsync(Guid organizationId, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<NightlifeListing> Items, int TotalCount)> SearchPublishedAsync(
        Guid? regionId,
        string? search,
        bool? featuredOnly,
        int offset,
        int limit,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<NightlifeListing>> ListPendingReviewAsync(CancellationToken cancellationToken = default);
    void Add(NightlifeListing item);
    void Update(NightlifeListing item);
}
