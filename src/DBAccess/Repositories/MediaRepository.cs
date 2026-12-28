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

    public async Task DetachReferencesAsync(Guid mediaId, CancellationToken cancellationToken = default)
    {
        var properties = await dbContext.Properties
            .Where(p =>
                p.CoverMediaId == mediaId ||
                p.LogoMediaId == mediaId ||
                p.LicenseMediaId == mediaId ||
                p.GalleryMediaIds.Contains(mediaId))
            .ToListAsync(cancellationToken);

        foreach (var prop in properties)
        {
            if (prop.CoverMediaId == mediaId) prop.CoverMediaId = null;
            if (prop.LogoMediaId == mediaId) prop.LogoMediaId = null;
            if (prop.LicenseMediaId == mediaId) prop.LicenseMediaId = null;
            if (prop.GalleryMediaIds.Contains(mediaId))
            {
                prop.GalleryMediaIds = prop.GalleryMediaIds.Where(id => id != mediaId).ToArray();
            }
        }

        var roomTypes = await dbContext.RoomTypes
            .Where(r => r.GalleryMediaIds.Contains(mediaId))
            .ToListAsync(cancellationToken);

        foreach (var room in roomTypes)
        {
            room.GalleryMediaIds = room.GalleryMediaIds.Where(id => id != mediaId).ToArray();
        }
    }
}
