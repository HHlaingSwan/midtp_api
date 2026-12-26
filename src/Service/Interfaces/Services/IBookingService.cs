using Idtp.Entity.Common;
using Idtp.Service.Common.Models;
using Idtp.Service.Dtos.Bookings;

namespace Idtp.Service.Interfaces.Services;

public interface IBookingService
{
    Task<Result<BookingPreviewResponse>> PreviewAsync(
        BookingPreviewRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<TravelerBookingDto>> CreateBookingAsync(
        Guid travelerUserId,
        CreateBookingRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<PagedResponse<TravelerBookingDto>>> ListMyBookingsAsync(
        Guid travelerUserId,
        string? status,
        PaginationParams pagination,
        CancellationToken cancellationToken = default);

    Task<Result<TravelerBookingDto>> GetMyBookingAsync(
        Guid travelerUserId,
        Guid bookingId,
        CancellationToken cancellationToken = default);

    Task<Result<TravelerBookingDto>> WithdrawMyBookingAsync(
        Guid travelerUserId,
        Guid bookingId,
        CancellationToken cancellationToken = default);

    Task<Result<PagedResponse<ProviderBookingDto>>> ListProviderBookingsAsync(
        Guid actorUserId,
        Guid organizationId,
        string? serviceKind,
        string? status,
        DateOnly? fromDate,
        DateOnly? toDate,
        PaginationParams pagination,
        CancellationToken cancellationToken = default);

    Task<Result<ProviderBookingDto>> GetProviderBookingAsync(
        Guid actorUserId,
        Guid organizationId,
        Guid bookingId,
        CancellationToken cancellationToken = default);

    Task<Result<ProviderBookingDto>> ClaimBookingAsync(
        Guid actorUserId,
        Guid organizationId,
        Guid bookingId,
        CancellationToken cancellationToken = default);

    Task<Result<ProviderBookingDto>> ConfirmBookingAsync(
        Guid actorUserId,
        Guid organizationId,
        Guid bookingId,
        ProviderBookingDecisionRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<ProviderBookingDto>> DeclineBookingAsync(
        Guid actorUserId,
        Guid organizationId,
        Guid bookingId,
        ProviderBookingDecisionRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<ProviderBookingDto>> ReleaseConfirmedBookingAsync(
        Guid actorUserId,
        Guid organizationId,
        Guid bookingId,
        ProviderBookingDecisionRequest request,
        CancellationToken cancellationToken = default);
}
