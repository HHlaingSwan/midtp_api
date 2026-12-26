namespace Idtp.Service.Dtos.Bookings;

public sealed record BookingTermsSnapshotDto(
    string ServiceKind,
    string ListingNameEn,
    string ListingNameMy,
    string? SubItemNameEn,
    string? SubItemNameMy,
    decimal UnitPrice,
    string Currency,
    int DurationDaysOrNights,
    int UnitsOrPax,
    decimal TotalAmount,
    string? CancellationPolicy);

public sealed record BookingPreviewRequest(
    string ServiceKind,
    Guid TargetId,
    Guid? RoomTypeId,
    DateOnly StartDate,
    DateOnly EndDate,
    int Adults = 1,
    int Children = 0,
    int UnitsOrPax = 1);

public sealed record BookingPreviewResponse(
    Guid OrganizationId,
    Guid? RegionId,
    BookingTermsSnapshotDto Terms);

public sealed record CreateBookingRequest(
    string ServiceKind,
    Guid TargetId,
    Guid? RoomTypeId,
    DateOnly StartDate,
    DateOnly EndDate,
    int Adults = 1,
    int Children = 0,
    int UnitsOrPax = 1,
    string? TravelerPhone = null,
    string? TravelerNote = null);

public sealed record TravelerBookingDto(
    Guid Id,
    string BookingCode,
    Guid OrganizationId,
    string ServiceKind,
    Guid TargetId,
    Guid? RoomTypeId,
    string Status,
    DateOnly StartDate,
    DateOnly EndDate,
    int Adults,
    int Children,
    int UnitsOrPax,
    decimal UnitPrice,
    decimal TotalAmount,
    string Currency,
    BookingTermsSnapshotDto? Terms,
    string TravelerEmail,
    string? TravelerPhone,
    string? TravelerNote,
    string? DecisionReason,
    DateTimeOffset ExpiresAt,
    DateTimeOffset? DecidedAt,
    uint Version,
    DateTimeOffset CreatedAt);

public sealed record ProviderBookingDto(
    Guid Id,
    string BookingCode,
    Guid TravelerUserId,
    Guid OrganizationId,
    string ServiceKind,
    Guid TargetId,
    Guid? RoomTypeId,
    string Status,
    DateOnly StartDate,
    DateOnly EndDate,
    int Adults,
    int Children,
    int UnitsOrPax,
    decimal UnitPrice,
    decimal TotalAmount,
    string Currency,
    BookingTermsSnapshotDto? Terms,
    string TravelerEmail,
    string? TravelerPhone,
    string? TravelerNote,
    Guid? ClaimedByUserId,
    DateTimeOffset? ClaimedAt,
    Guid? DecidedByUserId,
    DateTimeOffset? DecidedAt,
    string? DecisionReason,
    string? PrivateOperatorNote,
    DateTimeOffset ExpiresAt,
    uint Version,
    DateTimeOffset CreatedAt);

public sealed record ProviderBookingDecisionRequest(
    string? DecisionReason = null,
    string? PrivateOperatorNote = null,
    uint? ExpectedVersion = null);

public sealed record CreateEnquiryRequest(
    string Category,
    Guid TargetId,
    string Subject,
    string Message,
    string ContactPhone,
    string? ContactEmail = null);

public sealed record ReplyEnquiryRequest(
    string ReplyMessage,
    string? PrivateOperatorNote = null,
    uint? ExpectedVersion = null);

public sealed record TravelerEnquiryDto(
    Guid Id,
    Guid OrganizationId,
    string Category,
    Guid TargetId,
    string Status,
    string Subject,
    string Message,
    string? ContactEmail,
    string ContactPhone,
    string? ReplyMessage,
    DateTimeOffset? RepliedAt,
    uint Version,
    DateTimeOffset CreatedAt);

public sealed record ProviderEnquiryDto(
    Guid Id,
    Guid TravelerUserId,
    Guid OrganizationId,
    string Category,
    Guid TargetId,
    string Status,
    string Subject,
    string Message,
    string? ContactEmail,
    string ContactPhone,
    string? ReplyMessage,
    string? PrivateOperatorNote,
    Guid? RepliedByUserId,
    DateTimeOffset? RepliedAt,
    uint Version,
    DateTimeOffset CreatedAt);

public sealed record NotificationDto(
    Guid Id,
    Guid? OrganizationId,
    string Type,
    string TitleEn,
    string TitleMy,
    string BodyEn,
    string BodyMy,
    string? ReferenceType,
    Guid? ReferenceId,
    bool IsRead,
    DateTimeOffset? ReadAt,
    DateTimeOffset CreatedAt);

public sealed record NotificationInboxResponse(
    IReadOnlyList<NotificationDto> Items,
    int TotalCount,
    int UnreadCount,
    int Page,
    int PageSize);
