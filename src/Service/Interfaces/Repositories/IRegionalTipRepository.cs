using Idtp.Entity.Entities;
using Idtp.Entity.Enums;

namespace Idtp.Service.Interfaces.Repositories;

public interface IRegionalTipRepository
{
    Task<RegionalTip?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<RegionalTip> Items, int TotalCount)> ListAsync(
        Guid? regionId,
        RegionalTipType? tipType,
        ListingStatus? status,
        string? search,
        int offset,
        int limit,
        CancellationToken cancellationToken = default);
    void Add(RegionalTip tip);
    void Update(RegionalTip tip);
}
