namespace Idtp.Service.Dtos.Reports;

public sealed record CategoryStatusCountDto(
    string Category,
    string Status,
    int Count);

public sealed record BookingStatusCountDto(
    string ServiceKind,
    string Status,
    int Count);

public sealed record MonthlyCountDto(
    string Month,
    int Count);

public sealed record DashboardOverviewDto(
    int TotalUsers,
    int TotalVerifiedOrganizations,
    int TotalPublishedListings,
    int TotalPendingReviews,
    int TotalPendingBookings,
    IReadOnlyList<CategoryStatusCountDto> OrganizationsByCategoryAndStatus,
    IReadOnlyList<CategoryStatusCountDto> ListingsByCategoryAndStatus,
    IReadOnlyList<BookingStatusCountDto> BookingsByKindAndStatus,
    IReadOnlyList<MonthlyCountDto> TravelerRegistrationsByMonth);

public sealed record CatalogExportRowDto(
    string ListingKind,
    Guid ListingId,
    Guid OrganizationId,
    string? RegionCode,
    string NameEn,
    string NameMy,
    string Status,
    bool IsFeatured,
    DateTimeOffset? PublishedAt,
    DateTimeOffset CreatedAt);

public sealed record BookingExportRowDto(
    string BookingCode,
    Guid BookingId,
    Guid OrganizationId,
    string? RegionCode,
    string ServiceKind,
    string Status,
    DateOnly StartDate,
    DateOnly EndDate,
    int UnitsOrPax,
    decimal TotalAmount,
    string Currency,
    DateTimeOffset CreatedAt,
    DateTimeOffset? DecidedAt);

public sealed record AuditLogDto(
    Guid Id,
    Guid? ActorUserId,
    string? ActorEmail,
    string Action,
    string EntityType,
    string EntityId,
    string Outcome,
    string? DetailsJson,
    string? IpAddress,
    string? TraceId,
    DateTimeOffset CreatedAt);

public sealed record CsvExportFile(
    byte[] Content,
    string FileName);

public sealed record AdminBookingReportItemDto(
    Guid BookingId,
    string BookingCode,
    Guid OrganizationId,
    string OrganizationNameEn,
    string OrganizationNameMy,
    Guid? RegionId,
    string? RegionNameEn,
    string? RegionNameMy,
    string ServiceKind,
    string Status,
    DateOnly StartDate,
    DateOnly EndDate,
    int Adults,
    int Children,
    int UnitsOrPax,
    decimal TotalAmount,
    string Currency,
    string TravelerEmail,
    DateTimeOffset CreatedAt,
    DateTimeOffset? DecidedAt);

public sealed record AdminOrganizationReportItemDto(
    Guid OrganizationId,
    string Category,
    string Status,
    string LegalNameEn,
    string LegalNameMy,
    Guid? RegionId,
    string? RegionNameEn,
    string? RegionNameMy,
    int TotalListings,
    int PublishedListings,
    int TotalBookings,
    int ConfirmedBookings,
    DateTimeOffset CreatedAt);
