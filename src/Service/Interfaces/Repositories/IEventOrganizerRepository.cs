using Idtp.Entity.Entities;

namespace Idtp.Service.Interfaces.Repositories;

public interface IEventOrganizerRepository
{
    Task<EventOrganizerListing?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<EventOrganizerListing>> ListByOrganizationAsync(Guid organizationId, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<EventOrganizerListing> Items, int TotalCount)> SearchPublishedAsync(
        Guid? regionId,
        string? search,
        bool? featuredOnly,
        int offset,
        int limit,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<EventOrganizerListing>> ListPendingReviewAsync(CancellationToken cancellationToken = default);
    void Add(EventOrganizerListing item);
    void Update(EventOrganizerListing item);
}
