using Idtp.Entity.Entities;

namespace Idtp.Service.Interfaces.Repositories;

public interface IWellnessRepository
{
    Task<WellnessListing?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<WellnessListing>> ListByOrganizationAsync(Guid organizationId, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<WellnessListing> Items, int TotalCount)> SearchPublishedAsync(
        Guid? regionId,
        string? search,
        bool? featuredOnly,
        int offset,
        int limit,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<WellnessListing>> ListPendingReviewAsync(CancellationToken cancellationToken = default);
    void Add(WellnessListing item);
    void Update(WellnessListing item);
}
