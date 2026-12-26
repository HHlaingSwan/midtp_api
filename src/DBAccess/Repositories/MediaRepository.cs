using Idtp.DBAccess.Context;
using Idtp.Entity.Entities;
using Idtp.Service.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Idtp.DBAccess.Repositories;

internal sealed class MediaRepository(AppDbContext dbContext) : IMediaRepository
{
    public Task<MediaFile?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.MediaFiles.FirstOrDefaultAsync(m => m.Id == id, cancellationToken);

    public async Task<IReadOnlyList<MediaFile>> ListByOrganizationAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default) =>
        await dbContext.MediaFiles
            .Where(m => m.OrganizationId == organizationId)
            .OrderByDescending(m => m.CreatedAt)
            .ToListAsync(cancellationToken);

    public void Add(MediaFile mediaFile) => dbContext.MediaFiles.Add(mediaFile);

    public void Remove(MediaFile mediaFile) => dbContext.MediaFiles.Remove(mediaFile);
}
