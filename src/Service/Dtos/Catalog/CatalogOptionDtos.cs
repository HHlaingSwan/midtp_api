namespace Idtp.Service.Dtos.Catalog;

public static class CatalogOptionGroups
{
    public const string PropertyCategory = "property_category";
    public const string HotelAmenity = "hotel_amenity";
    public const string InRoomAmenity = "in_room_amenity";
    public const string CancellationPolicy = "cancellation_policy";
    public const string PaymentMethod = "payment_method";
    public const string SafetyAccessibility = "safety_accessibility";
    public const string BedType = "bed_type";
    public const string RoomCategory = "room_category";
    public const string DiningCategory = "dining_category";
    public const string CuisineType = "cuisine_type";
    public const string DiningAmenity = "dining_amenity";
    public const string ReservationPolicy = "reservation_policy";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        PropertyCategory,
        HotelAmenity,
        InRoomAmenity,
        CancellationPolicy,
        PaymentMethod,
        SafetyAccessibility,
        BedType,
        RoomCategory,
        DiningCategory,
        CuisineType,
        DiningAmenity,
        ReservationPolicy
    };

    public static readonly IReadOnlySet<string> ProviderCustomizable = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        BedType,
        RoomCategory
    };
}

public sealed record CatalogOptionDto(
    Guid Id,
    string Group,
    string? SubGroup,
    string Code,
    string NameEn,
    string NameMy,
    Guid? OrganizationId,
    int SortOrder,
    bool IsActive,
    uint Version);

public sealed record CreateCatalogOptionRequest(
    string Group,
    string? SubGroup,
    string Code,
    string NameEn,
    string NameMy,
    int SortOrder = 0,
    bool IsActive = true);

public sealed record UpdateCatalogOptionRequest(
    string? SubGroup,
    string NameEn,
    string NameMy,
    int SortOrder = 0,
    bool IsActive = true,
    uint? ExpectedVersion = null);

public sealed record CreateProviderCatalogOptionRequest(
    string Group,
    string NameEn,
    string NameMy);
