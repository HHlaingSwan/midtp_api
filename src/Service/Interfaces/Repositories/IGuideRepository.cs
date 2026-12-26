using Idtp.Entity.Entities;

namespace Idtp.Service.Interfaces.Repositories;

public interface IGuideRepository
{
    Task<GuideProfile?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<GuideProfile>> ListByOrganizationAsync(Guid organizationId, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<GuideProfile> Items, int TotalCount)> SearchPublishedAsync(
        Guid? regionId,
        string? language,
        string? search,
        bool? featuredOnly,
        int offset,
        int limit,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<GuideProfile>> ListPendingReviewAsync(CancellationToken cancellationToken = default);

    void Add(GuideProfile guide);
    void Update(GuideProfile guide);
}
