using Idtp.Entity.Entities;

namespace Idtp.Service.Interfaces.Repositories;

public interface IRetailRepository
{
    Task<RetailListing?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RetailListing>> ListByOrganizationAsync(Guid organizationId, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<RetailListing> Items, int TotalCount)> SearchPublishedAsync(
        Guid? regionId,
        string? search,
        bool? featuredOnly,
        int offset,
        int limit,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RetailListing>> ListPendingReviewAsync(CancellationToken cancellationToken = default);
    void Add(RetailListing item);
    void Update(RetailListing item);
}
