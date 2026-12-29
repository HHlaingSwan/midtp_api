using Idtp.Entity.Entities;

namespace Idtp.Service.Interfaces.Repositories;

public interface ITourRepository
{
    Task<TourOperatorProfile?> GetOperatorProfileByOrganizationAsync(Guid organizationId, CancellationToken cancellationToken = default);
    Task<TourOperatorProfile?> GetOperatorProfileByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<TourPackage?> GetPackageByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TourPackage>> ListPackagesByOrganizationAsync(Guid organizationId, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<TourPackage> Items, int TotalCount)> SearchPublishedPackagesAsync(
        Guid? regionId,
        int? maxDurationDays,
        decimal? maxPrice,
        string? search,
        bool? featuredOnly,
        int offset,
        int limit,
        CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<TourOperatorProfile> Items, int TotalCount)> SearchPublishedOperatorsAsync(
        Guid? regionId,
        string? search,
        bool? featuredOnly,
        int offset,
        int limit,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TourOperatorProfile>> ListPendingOperatorsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TourPackage>> ListPendingPackagesAsync(CancellationToken cancellationToken = default);

    void AddOperatorProfile(TourOperatorProfile profile);
    void UpdateOperatorProfile(TourOperatorProfile profile);
    void AddPackage(TourPackage package);
    void UpdatePackage(TourPackage package);
    void RemovePackage(TourPackage package);
}
