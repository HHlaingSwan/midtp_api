using Idtp.Entity.Entities;

namespace Idtp.Service.Interfaces.Repositories;

public interface IDiningRepository
{
    Task<DiningListing?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DiningListing>> ListByOrganizationAsync(Guid organizationId, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<DiningListing> Items, int TotalCount)> SearchPublishedAsync(
        Guid? regionId,
        string? search,
        bool? featuredOnly,
        int offset,
        int limit,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DiningListing>> ListPendingReviewAsync(CancellationToken cancellationToken = default);
    void Add(DiningListing item);
    void Update(DiningListing item);
}
