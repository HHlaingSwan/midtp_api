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

    public void AddRange(IEnumerable<MediaFile> mediaFiles) => dbContext.MediaFiles.AddRange(mediaFiles);

    public void Remove(MediaFile mediaFile) => dbContext.MediaFiles.Remove(mediaFile);

    public async Task DetachReferencesAsync(Guid mediaId, CancellationToken cancellationToken = default)
    {
        // Pure set-based PostgreSQL UPDATEs using array_remove — zero rows loaded into memory, zero C# loops
        await dbContext.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE properties
            SET cover_media_id = CASE WHEN cover_media_id = {mediaId} THEN NULL ELSE cover_media_id END,
                logo_media_id = CASE WHEN logo_media_id = {mediaId} THEN NULL ELSE logo_media_id END,
                license_media_id = CASE WHEN license_media_id = {mediaId} THEN NULL ELSE license_media_id END,
                gallery_media_ids = array_remove(gallery_media_ids, {mediaId})
            WHERE cover_media_id = {mediaId}
               OR logo_media_id = {mediaId}
               OR license_media_id = {mediaId}
               OR {mediaId} = ANY(gallery_media_ids);
            """, cancellationToken);

        await dbContext.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE room_types
            SET gallery_media_ids = array_remove(gallery_media_ids, {mediaId})
            WHERE {mediaId} = ANY(gallery_media_ids);
            """, cancellationToken);

        await dbContext.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE tour_operator_profiles
            SET logo_media_id = CASE WHEN logo_media_id = {mediaId} THEN NULL ELSE logo_media_id END,
                cover_media_id = CASE WHEN cover_media_id = {mediaId} THEN NULL ELSE cover_media_id END,
                regional_license_media_id = CASE WHEN regional_license_media_id = {mediaId} THEN NULL ELSE regional_license_media_id END,
                umta_license_media_id = CASE WHEN umta_license_media_id = {mediaId} THEN NULL ELSE umta_license_media_id END,
                ministry_license_media_id = CASE WHEN ministry_license_media_id = {mediaId} THEN NULL ELSE ministry_license_media_id END,
                dica_license_media_id = CASE WHEN dica_license_media_id = {mediaId} THEN NULL ELSE dica_license_media_id END,
                umta_member_card_media_id = CASE WHEN umta_member_card_media_id = {mediaId} THEN NULL ELSE umta_member_card_media_id END,
                gallery_media_ids = array_remove(gallery_media_ids, {mediaId})
            WHERE logo_media_id = {mediaId}
               OR cover_media_id = {mediaId}
               OR regional_license_media_id = {mediaId}
               OR umta_license_media_id = {mediaId}
               OR ministry_license_media_id = {mediaId}
               OR dica_license_media_id = {mediaId}
               OR umta_member_card_media_id = {mediaId}
               OR {mediaId} = ANY(gallery_media_ids);
            """, cancellationToken);

        await dbContext.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE tour_packages
            SET cover_media_id = CASE WHEN cover_media_id = {mediaId} THEN NULL ELSE cover_media_id END,
                gallery_media_ids = array_remove(gallery_media_ids, {mediaId})
            WHERE cover_media_id = {mediaId}
               OR {mediaId} = ANY(gallery_media_ids);
            """, cancellationToken);

        await dbContext.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE guide_profiles
            SET cover_media_id = CASE WHEN cover_media_id = {mediaId} THEN NULL ELSE cover_media_id END,
                license_media_id = CASE WHEN license_media_id = {mediaId} THEN NULL ELSE license_media_id END,
                gallery_media_ids = array_remove(gallery_media_ids, {mediaId})
            WHERE cover_media_id = {mediaId}
               OR license_media_id = {mediaId}
               OR {mediaId} = ANY(gallery_media_ids);
            """, cancellationToken);

        await dbContext.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE dining_listings
            SET logo_media_id = CASE WHEN logo_media_id = {mediaId} THEN NULL ELSE logo_media_id END,
                cover_media_id = CASE WHEN cover_media_id = {mediaId} THEN NULL ELSE cover_media_id END,
                license_media_id = CASE WHEN license_media_id = {mediaId} THEN NULL ELSE license_media_id END,
                interior_media_ids = array_remove(interior_media_ids, {mediaId}),
                dish_media_ids = array_remove(dish_media_ids, {mediaId}),
                menu_media_ids = array_remove(menu_media_ids, {mediaId}),
                gallery_media_ids = array_remove(gallery_media_ids, {mediaId})
            WHERE logo_media_id = {mediaId}
               OR cover_media_id = {mediaId}
               OR license_media_id = {mediaId}
               OR {mediaId} = ANY(interior_media_ids)
               OR {mediaId} = ANY(dish_media_ids)
               OR {mediaId} = ANY(menu_media_ids)
               OR {mediaId} = ANY(gallery_media_ids);
            """, cancellationToken);
    }
}
