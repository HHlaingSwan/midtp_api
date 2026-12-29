namespace Idtp.Service.Dtos.Organizations;

public sealed record HotelImportRowPreviewDto(
    int RowNumber,
    string? PropertyRef,
    string HotelNameEn,
    string HotelNameMy,
    string Category,
    int? StarRating,
    string? StateRegionInput,
    string? ResolvedRegionName,
    string? TownshipInput,
    string? ResolvedTownshipName,
    string? OwnerEmail,
    string OwnerAccountAction,
    int AmenityCount,
    int RoomTypeCount,
    bool IsValid,
    IReadOnlyList<string> Errors,
    IReadOnlyList<string> Warnings,
    Guid? CreatedOrganizationId = null,
    Guid? CreatedPropertyId = null);

public sealed record HotelImportResultDto(
    bool DryRun,
    string DetectedHotelSheet,
    string? DetectedRoomSheet,
    int TotalRows,
    int ValidRows,
    int ErrorRows,
    int ImportedCount,
    string DefaultPassword,
    IReadOnlyList<HotelImportRowPreviewDto> Rows);
