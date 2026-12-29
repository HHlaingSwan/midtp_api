using Idtp.DBAccess.Context;
using Idtp.Entity.Entities;
using Idtp.Entity.Enums;
using Idtp.Service.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Idtp.DBAccess.Repositories;

internal sealed class HotelRepository(AppDbContext dbContext) : IHotelRepository
{
    public Task<Property?> GetPropertyByIdAsync(
        Guid id,
        bool includeRooms = false,
        CancellationToken cancellationToken = default) =>
        includeRooms
            ? dbContext.Properties.Include(p => p.RoomTypes).FirstOrDefaultAsync(p => p.Id == id, cancellationToken)
            : dbContext.Properties.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Property>> ListByOrganizationAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default) =>
        await dbContext.Properties
            .Include(p => p.RoomTypes)
            .Where(p => p.OrganizationId == organizationId)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync(cancellationToken);

    public Task<RoomType?> GetRoomTypeByIdAsync(
        Guid propertyId,
        Guid roomTypeId,
        CancellationToken cancellationToken = default) =>
        dbContext.RoomTypes.FirstOrDefaultAsync(
            r => r.PropertyId == propertyId && r.Id == roomTypeId,
            cancellationToken);

    public async Task<IReadOnlyList<RoomType>> ListRoomTypesAsync(
        Guid propertyId,
        CancellationToken cancellationToken = default) =>
        await dbContext.RoomTypes
            .Where(r => r.PropertyId == propertyId)
            .OrderBy(r => r.BasePrice)
            .ToListAsync(cancellationToken);

    public async Task<(IReadOnlyList<Property> Items, int TotalCount)> SearchPublishedAsync(
        Guid? regionId,
        AccommodationType? propertyType,
        int? minStars,
        string? amenity,
        string? search,
        bool? featuredOnly,
        int offset,
        int limit,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Properties
            .Include(p => p.RoomTypes.Where(r => r.Status == ListingStatus.Published))
            .Where(p => p.Status == ListingStatus.Published
                && p.Organization != null
                && p.Organization.Status == OrganizationStatus.Verified);

        if (regionId.HasValue)
        {
            query = query.Where(p => p.RegionId == regionId.Value || p.TownshipId == regionId.Value);
        }

        if (propertyType.HasValue)
        {
            query = query.Where(p => p.PropertyType == propertyType.Value);
        }

        if (minStars.HasValue)
        {
            query = query.Where(p => p.StarRating >= minStars.Value);
        }

        if (!string.IsNullOrWhiteSpace(amenity))
        {
            query = query.Where(p => p.Amenities.Contains(amenity));
        }

        if (featuredOnly == true)
        {
            query = query.Where(p => p.IsFeatured);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search}%";
            query = query.Where(p =>
                EF.Functions.ILike(p.NameEn, pattern) ||
                EF.Functions.ILike(p.NameMy, pattern) ||
                (p.DescriptionEn != null && EF.Functions.ILike(p.DescriptionEn, pattern)));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(p => p.IsFeatured)
            .ThenBy(p => p.FeaturedOrder ?? int.MaxValue)
            .ThenByDescending(p => p.PublishedAt)
            .Skip(offset)
            .Take(limit)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<IReadOnlyList<Property>> ListPendingReviewAsync(CancellationToken cancellationToken = default) =>
        await dbContext.Properties
            .Where(p => p.Status == ListingStatus.PendingReview)
            .OrderBy(p => p.SubmittedAt)
            .ToListAsync(cancellationToken);

    public void AddProperty(Property property) => dbContext.Properties.Add(property);

    public void AddPropertiesRange(IEnumerable<Property> properties) => dbContext.Properties.AddRange(properties);

    public void UpdateProperty(Property property) => dbContext.Properties.Update(property);

    public void AddRoomType(RoomType roomType) => dbContext.RoomTypes.Add(roomType);

    public void AddRoomTypesRange(IEnumerable<RoomType> roomTypes) => dbContext.RoomTypes.AddRange(roomTypes);

    public void UpdateRoomType(RoomType roomType) => dbContext.RoomTypes.Update(roomType);

    public void RemoveRoomType(RoomType roomType) => dbContext.RoomTypes.Remove(roomType);
}
