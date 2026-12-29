using Idtp.Entity.Entities;
using Idtp.Entity.Enums;

namespace Idtp.Service.Interfaces.Repositories;

public interface IHotelRepository
{
    Task<Property?> GetPropertyByIdAsync(Guid id, bool includeRooms = false, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Property>> ListByOrganizationAsync(Guid organizationId, CancellationToken cancellationToken = default);
    Task<RoomType?> GetRoomTypeByIdAsync(Guid propertyId, Guid roomTypeId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RoomType>> ListRoomTypesAsync(Guid propertyId, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<Property> Items, int TotalCount)> SearchPublishedAsync(
        Guid? regionId,
        AccommodationType? propertyType,
        int? minStars,
        string? amenity,
        string? search,
        bool? featuredOnly,
        int offset,
        int limit,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Property>> ListPendingReviewAsync(CancellationToken cancellationToken = default);

    void AddProperty(Property property);
    void AddPropertiesRange(IEnumerable<Property> properties);
    void UpdateProperty(Property property);
    void AddRoomType(RoomType roomType);
    void AddRoomTypesRange(IEnumerable<RoomType> roomTypes);
    void UpdateRoomType(RoomType roomType);
    void RemoveRoomType(RoomType roomType);
}
