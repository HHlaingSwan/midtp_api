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
        if (properties.Count > 0) dbContext.Properties.UpdateRange(properties);
        if (roomTypes.Count > 0) dbContext.RoomTypes.UpdateRange(roomTypes);

        var operators = await dbContext.TourOperatorProfiles
            .Where(t =>
                t.LogoMediaId == mediaId ||
                t.CoverMediaId == mediaId ||
                t.RegionalLicenseMediaId == mediaId ||
                t.UmtaLicenseMediaId == mediaId ||
                t.MinistryLicenseMediaId == mediaId ||
                t.DicaLicenseMediaId == mediaId ||
                t.UmtaMemberCardMediaId == mediaId ||
                t.GalleryMediaIds.Contains(mediaId))
            .ToListAsync(cancellationToken);

        foreach (var op in operators)
        {
            if (op.LogoMediaId == mediaId) op.LogoMediaId = null;
            if (op.CoverMediaId == mediaId) op.CoverMediaId = null;
            if (op.RegionalLicenseMediaId == mediaId) op.RegionalLicenseMediaId = null;
            if (op.UmtaLicenseMediaId == mediaId) op.UmtaLicenseMediaId = null;
            if (op.MinistryLicenseMediaId == mediaId) op.MinistryLicenseMediaId = null;
            if (op.DicaLicenseMediaId == mediaId) op.DicaLicenseMediaId = null;
            if (op.UmtaMemberCardMediaId == mediaId) op.UmtaMemberCardMediaId = null;
            if (op.GalleryMediaIds.Contains(mediaId))
            {
                op.GalleryMediaIds = op.GalleryMediaIds.Where(id => id != mediaId).ToArray();
            }
        }
        if (operators.Count > 0) dbContext.TourOperatorProfiles.UpdateRange(operators);

        var packages = await dbContext.TourPackages
            .Where(p => p.CoverMediaId == mediaId || p.GalleryMediaIds.Contains(mediaId))
            .ToListAsync(cancellationToken);

        foreach (var pkg in packages)
        {
            if (pkg.CoverMediaId == mediaId) pkg.CoverMediaId = null;
            if (pkg.GalleryMediaIds.Contains(mediaId))
            {
                pkg.GalleryMediaIds = pkg.GalleryMediaIds.Where(id => id != mediaId).ToArray();
            }
        }
        if (packages.Count > 0) dbContext.TourPackages.UpdateRange(packages);

        var guides = await dbContext.GuideProfiles
            .Where(g =>
                g.CoverMediaId == mediaId ||
                g.LicenseMediaId == mediaId ||
                g.GalleryMediaIds.Contains(mediaId))
            .ToListAsync(cancellationToken);

        foreach (var g in guides)
        {
            if (g.CoverMediaId == mediaId) g.CoverMediaId = null;
            if (g.LicenseMediaId == mediaId) g.LicenseMediaId = null;
            if (g.GalleryMediaIds.Contains(mediaId))
            {
                g.GalleryMediaIds = g.GalleryMediaIds.Where(id => id != mediaId).ToArray();
            }
        }
        if (guides.Count > 0) dbContext.GuideProfiles.UpdateRange(guides);
    }
}
