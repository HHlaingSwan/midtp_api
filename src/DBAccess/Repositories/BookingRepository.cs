using Idtp.DBAccess.Context;
using Idtp.Entity.Entities;
using Idtp.Entity.Enums;
using Idtp.Service.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Idtp.DBAccess.Repositories;

internal sealed class BookingRepository(AppDbContext dbContext) : IBookingRepository
{
    public Task<Booking?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Bookings.FirstOrDefaultAsync(b => b.Id == id, cancellationToken);

    public async Task<(IReadOnlyList<Booking> Items, int TotalCount)> ListByTravelerAsync(
        Guid travelerUserId,
        BookingStatus? status,
        int offset,
        int limit,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Bookings.Where(b => b.TravelerUserId == travelerUserId);
        if (status.HasValue)
        {
            query = query.Where(b => b.Status == status.Value);
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(b => b.CreatedAt)
            .Skip(offset)
            .Take(limit)
            .ToListAsync(cancellationToken);

        return (items, total);
    }

    public async Task<(IReadOnlyList<Booking> Items, int TotalCount)> ListByOrganizationAsync(
        Guid organizationId,
        BookingServiceKind? serviceKind,
        BookingStatus? status,
        DateOnly? fromDate,
        DateOnly? toDate,
        int offset,
        int limit,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Bookings.Where(b => b.OrganizationId == organizationId);

        if (serviceKind.HasValue)
        {
            query = query.Where(b => b.ServiceKind == serviceKind.Value);
        }

        if (status.HasValue)
        {
            query = query.Where(b => b.Status == status.Value);
        }

        if (fromDate.HasValue)
        {
            query = query.Where(b => b.EndDate >= fromDate.Value);
        }

        if (toDate.HasValue)
        {
            query = query.Where(b => b.StartDate <= toDate.Value);
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(b => b.CreatedAt)
            .Skip(offset)
            .Take(limit)
            .ToListAsync(cancellationToken);

        return (items, total);
    }

    public Task<int> ExpireOverduePendingAsync(DateTimeOffset now, CancellationToken cancellationToken = default) =>
        dbContext.Bookings
            .Where(b => b.Status == BookingStatus.Pending && b.ExpiresAt <= now)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(b => b.Status, BookingStatus.Expired)
                    .SetProperty(b => b.UpdatedAt, now),
                cancellationToken);

    public async Task<int> GetConfirmedRoomUnitsOverlapAsync(
        Guid propertyId,
        Guid roomTypeId,
        DateOnly startDate,
        DateOnly endDate,
        Guid? excludeBookingId = null,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Bookings.Where(b =>
            b.ServiceKind == BookingServiceKind.Accommodation &&
            b.TargetId == propertyId &&
            b.RoomTypeId == roomTypeId &&
            b.Status == BookingStatus.Confirmed &&
            b.StartDate < endDate &&
            b.EndDate > startDate);

        if (excludeBookingId.HasValue)
        {
            query = query.Where(b => b.Id != excludeBookingId.Value);
        }

        return await query.SumAsync(b => (int?)b.UnitsOrPax, cancellationToken) ?? 0;
    }

    public Task<bool> HasConfirmedGuideOverlapAsync(
        Guid guideId,
        DateOnly startDate,
        DateOnly endDate,
        Guid? excludeBookingId = null,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Bookings.Where(b =>
            b.ServiceKind == BookingServiceKind.TourGuide &&
            b.TargetId == guideId &&
            b.Status == BookingStatus.Confirmed &&
            b.StartDate <= endDate &&
            b.EndDate >= startDate);

        if (excludeBookingId.HasValue)
        {
            query = query.Where(b => b.Id != excludeBookingId.Value);
        }

        return query.AnyAsync(cancellationToken);
    }

    public void Add(Booking booking) => dbContext.Bookings.Add(booking);

    public void Update(Booking booking) => dbContext.Bookings.Update(booking);
}
