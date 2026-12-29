using Idtp.Entity.Entities;

namespace Idtp.Service.Interfaces.Repositories;

public interface IMediaRepository
{
    Task<MediaFile?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MediaFile>> ListByOrganizationAsync(Guid organizationId, CancellationToken cancellationToken = default);
    void Add(MediaFile mediaFile);
    void AddRange(IEnumerable<MediaFile> mediaFiles);
    void Remove(MediaFile mediaFile);
    Task DetachReferencesAsync(Guid mediaId, CancellationToken cancellationToken = default);
}
