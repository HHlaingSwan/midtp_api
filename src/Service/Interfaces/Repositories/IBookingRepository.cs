using Idtp.Entity.Entities;
using Idtp.Entity.Enums;

namespace Idtp.Service.Interfaces.Repositories;

public interface IBookingRepository
{
    Task<Booking?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<Booking> Items, int TotalCount)> ListByTravelerAsync(
        Guid travelerUserId,
        BookingStatus? status,
        int offset,
        int limit,
        CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<Booking> Items, int TotalCount)> ListByOrganizationAsync(
        Guid organizationId,
        BookingServiceKind? serviceKind,
        BookingStatus? status,
        DateOnly? fromDate,
        DateOnly? toDate,
        int offset,
        int limit,
        CancellationToken cancellationToken = default);
    Task<int> ExpireOverduePendingAsync(DateTimeOffset now, CancellationToken cancellationToken = default);
    Task<int> GetConfirmedRoomUnitsOverlapAsync(
        Guid propertyId,
        Guid roomTypeId,
        DateOnly startDate,
        DateOnly endDate,
        Guid? excludeBookingId = null,
        CancellationToken cancellationToken = default);
    Task<bool> HasConfirmedGuideOverlapAsync(
        Guid guideId,
        DateOnly startDate,
        DateOnly endDate,
        Guid? excludeBookingId = null,
        CancellationToken cancellationToken = default);

    void Add(Booking booking);
    void Update(Booking booking);
}
