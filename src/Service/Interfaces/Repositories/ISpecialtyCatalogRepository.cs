using Idtp.Entity.Entities;

namespace Idtp.Service.Interfaces.Repositories;

public interface ISpecialtyCatalogRepository
{
    Task<DiningListing?> GetDiningByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DiningListing>> ListDiningByOrgAsync(Guid organizationId, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<DiningListing> Items, int TotalCount)> SearchPublishedDiningAsync(Guid? regionId, string? search, int offset, int limit, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DiningListing>> ListPendingDiningAsync(CancellationToken cancellationToken = default);
    void AddDining(DiningListing item);
    void UpdateDining(DiningListing item);

    Task<WellnessListing?> GetWellnessByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<WellnessListing>> ListWellnessByOrgAsync(Guid organizationId, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<WellnessListing> Items, int TotalCount)> SearchPublishedWellnessAsync(Guid? regionId, string? search, int offset, int limit, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<WellnessListing>> ListPendingWellnessAsync(CancellationToken cancellationToken = default);
    void AddWellness(WellnessListing item);
    void UpdateWellness(WellnessListing item);

    Task<NightlifeListing?> GetNightlifeByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<NightlifeListing>> ListNightlifeByOrgAsync(Guid organizationId, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<NightlifeListing> Items, int TotalCount)> SearchPublishedNightlifeAsync(Guid? regionId, string? search, int offset, int limit, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<NightlifeListing>> ListPendingNightlifeAsync(CancellationToken cancellationToken = default);
    void AddNightlife(NightlifeListing item);
    void UpdateNightlife(NightlifeListing item);

    Task<GroundTransportListing?> GetGroundTransportByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<GroundTransportListing>> ListGroundTransportByOrgAsync(Guid organizationId, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<GroundTransportListing> Items, int TotalCount)> SearchPublishedGroundTransportAsync(Guid? regionId, string? search, int offset, int limit, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<GroundTransportListing>> ListPendingGroundTransportAsync(CancellationToken cancellationToken = default);
    void AddGroundTransport(GroundTransportListing item);
    void UpdateGroundTransport(GroundTransportListing item);

    Task<RetailListing?> GetRetailByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RetailListing>> ListRetailByOrgAsync(Guid organizationId, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<RetailListing> Items, int TotalCount)> SearchPublishedRetailAsync(Guid? regionId, string? search, int offset, int limit, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RetailListing>> ListPendingRetailAsync(CancellationToken cancellationToken = default);
    void AddRetail(RetailListing item);
    void UpdateRetail(RetailListing item);

    Task<EventOrganizerListing?> GetEventOrganizerByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<EventOrganizerListing>> ListEventOrganizerByOrgAsync(Guid organizationId, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<EventOrganizerListing> Items, int TotalCount)> SearchPublishedEventOrganizersAsync(Guid? regionId, string? search, int offset, int limit, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<EventOrganizerListing>> ListPendingEventOrganizersAsync(CancellationToken cancellationToken = default);
    void AddEventOrganizer(EventOrganizerListing item);
    void UpdateEventOrganizer(EventOrganizerListing item);
}
