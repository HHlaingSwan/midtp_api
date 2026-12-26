using Idtp.Entity.Entities;

namespace Idtp.Service.Interfaces.Repositories;

public interface IGroundTransportRepository
{
    Task<GroundTransportListing?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<GroundTransportListing>> ListByOrganizationAsync(Guid organizationId, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<GroundTransportListing> Items, int TotalCount)> SearchPublishedAsync(
        Guid? regionId,
        string? search,
        bool? featuredOnly,
        int offset,
        int limit,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<GroundTransportListing>> ListPendingReviewAsync(CancellationToken cancellationToken = default);
    void Add(GroundTransportListing item);
    void Update(GroundTransportListing item);
}
