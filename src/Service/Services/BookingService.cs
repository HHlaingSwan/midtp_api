using System.Globalization;
using System.Security.Cryptography;
using Idtp.Entity.Common;
using Idtp.Entity.Entities;
using Idtp.Entity.Enums;
using Idtp.Service.Common.Interfaces;
using Idtp.Service.Common.Models;
using Idtp.Service.Dtos;
using Idtp.Service.Dtos.Bookings;
using Idtp.Service.Interfaces.Repositories;
using Idtp.Service.Interfaces.Services;

namespace Idtp.Service.Services;

public sealed class BookingService(
    IBookingRepository bookingRepository,
    IUserRepository userRepository,
    IOrganizationRepository organizationRepository,
    IHotelRepository hotelRepository,
    ITourRepository tourRepository,
    IGuideRepository guideRepository,
    INotificationRepository notificationRepository,
    IOrganizationAccessGuard accessGuard,
    IEmailSender emailSender,
    IAuditService auditService,
    IUnitOfWork unitOfWork,
    IClock clock) : IBookingService
{
    public async Task<Result<BookingPreviewResponse>> PreviewAsync(
        BookingPreviewRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        return await CalculateTermsAsync(
            request.ServiceKind,
            request.TargetId,
            request.RoomTypeId,
            request.StartDate,
            request.EndDate,
            request.Adults,
            request.Children,
            request.UnitsOrPax,
            cancellationToken);
    }

    public async Task<Result<TravelerBookingDto>> CreateBookingAsync(
        Guid travelerUserId,
        CreateBookingRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var traveler = await userRepository.GetByIdAsync(travelerUserId, cancellationToken);
        if (traveler is null || string.IsNullOrWhiteSpace(traveler.Email))
        {
            return Result<TravelerBookingDto>.Failure(
                AppError.Validation("verified_email_required", "A traveler account with an email address is required to submit booking requests."));
        }

        var previewResult = await CalculateTermsAsync(
            request.ServiceKind,
            request.TargetId,
            request.RoomTypeId,
            request.StartDate,
            request.EndDate,
            request.Adults,
            request.Children,
            request.UnitsOrPax,
            cancellationToken);

        if (previewResult.IsFailure)
        {
            return Result<TravelerBookingDto>.Failure(previewResult.Error!.Value);
        }

        var preview = previewResult.Value!;
        var terms = preview.Terms;
        var now = clock.UtcNow;
        var serviceKind = Enum.Parse<BookingServiceKind>(terms.ServiceKind, ignoreCase: true);

        var booking = new Booking
        {
            Id = Guid.NewGuid(),
            BookingCode = GenerateBookingCode(now),
            TravelerUserId = travelerUserId,
            OrganizationId = preview.OrganizationId,
            RegionId = preview.RegionId,
            ServiceKind = serviceKind,
            TargetId = request.TargetId,
            RoomTypeId = request.RoomTypeId,
            Status = BookingStatus.Pending,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            Adults = request.Adults,
            Children = request.Children,
            UnitsOrPax = request.UnitsOrPax,
            UnitPrice = terms.UnitPrice,
            TotalAmount = terms.TotalAmount,
            Currency = terms.Currency,
            TermsSnapshotJson = CatalogMappings.SerializeJson(terms)!,
            TravelerEmail = traveler.Email,
            TravelerPhone = CatalogWorkflow.TrimOrNull(request.TravelerPhone) ?? traveler.Phone,
            TravelerNote = CatalogWorkflow.TrimOrNull(request.TravelerNote),
            ExpiresAt = now.Add(Booking.PendingLifetime),
            CreatedAt = now
        };

        bookingRepository.Add(booking);

        var members = await organizationRepository.ListMembersAsync(preview.OrganizationId, cancellationToken);
        var reviewerIds = members
            .Where(m => m.Status == OrganizationMemberStatus.Active &&
                        m.UserId.HasValue &&
                        m.HasPermission(OrganizationPermissions.BookingReview))
            .Select(m => m.UserId!.Value)
            .Distinct()
            .ToArray();

        if (reviewerIds.Length > 0)
        {
            var providerNotices = reviewerIds.Select(uid => new Notification
            {
                Id = Guid.NewGuid(),
                RecipientUserId = uid,
                OrganizationId = preview.OrganizationId,
                Type = NotificationType.BookingRequested,
                TitleEn = $"New booking request {booking.BookingCode}",
                TitleMy = $"ဘိုကင်တောင်းဆိုမှုအသစ် {booking.BookingCode}",
                BodyEn = $"New {terms.ServiceKind} request for {terms.ListingNameEn} ({booking.StartDate:yyyy-MM-dd}).",
                BodyMy = $"{terms.ListingNameMy} အတွက် ဘိုကင်တောင်းဆိုမှုအသစ် ({booking.StartDate:yyyy-MM-dd})။",
                ReferenceType = "Booking",
                ReferenceId = booking.Id,
                CreatedAt = now
            });
            notificationRepository.AddRange(providerNotices);
        }

        emailSender.Enqueue(
            booking.TravelerEmail,
            $"Booking Request Received ({booking.BookingCode})",
            $"Your booking request {booking.BookingCode} for {terms.ListingNameEn} ({booking.StartDate:yyyy-MM-dd} to {booking.EndDate:yyyy-MM-dd}) has been submitted for provider review. It expires at {booking.ExpiresAt:u} if unreviewed.");

        auditService.Record(
            travelerUserId,
            "booking.created",
            "Booking",
            booking.Id.ToString("D"),
            details: new { booking.BookingCode, ServiceKind = booking.ServiceKind.ToString(), booking.TotalAmount, booking.Currency },
            actorEmail: traveler.Email);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<TravelerBookingDto>.Success(ToTravelerDto(booking, now));
    }

    public async Task<Result<PagedResponse<TravelerBookingDto>>> ListMyBookingsAsync(
        Guid travelerUserId,
        string? status,
        PaginationParams pagination,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pagination);

        BookingStatus? parsedStatus = null;
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Enum.TryParse<BookingStatus>(status, ignoreCase: true, out var st))
            {
                return Result<PagedResponse<TravelerBookingDto>>.Failure(
                    AppError.Validation("invalid_booking_status", "Unknown booking status."));
            }
            parsedStatus = st;
        }

        var (items, totalCount) = await bookingRepository.ListByTravelerAsync(
            travelerUserId,
            parsedStatus,
            pagination.Offset,
            pagination.PageSize,
            cancellationToken);

        var now = clock.UtcNow;
        var dtos = items.Select(b => ToTravelerDto(b, now)).ToArray();
        return Result<PagedResponse<TravelerBookingDto>>.Success(
            new PagedResponse<TravelerBookingDto>(dtos, totalCount, pagination.Page, pagination.PageSize));
    }

    public async Task<Result<TravelerBookingDto>> GetMyBookingAsync(
        Guid travelerUserId,
        Guid bookingId,
        CancellationToken cancellationToken = default)
    {
        var booking = await bookingRepository.GetByIdAsync(bookingId, cancellationToken);
        if (booking is null || booking.TravelerUserId != travelerUserId)
        {
            return Result<TravelerBookingDto>.Failure(
                AppError.NotFound("booking_not_found", "Booking was not found."));
        }

        return Result<TravelerBookingDto>.Success(ToTravelerDto(booking, clock.UtcNow));
    }

    public async Task<Result<TravelerBookingDto>> WithdrawMyBookingAsync(
        Guid travelerUserId,
        Guid bookingId,
        CancellationToken cancellationToken = default)
    {
        var booking = await bookingRepository.GetByIdAsync(bookingId, cancellationToken);
        if (booking is null || booking.TravelerUserId != travelerUserId)
        {
            return Result<TravelerBookingDto>.Failure(
                AppError.NotFound("booking_not_found", "Booking was not found."));
        }

        var now = clock.UtcNow;
        if (booking.GetEffectiveStatus(now) != BookingStatus.Pending)
        {
            return Result<TravelerBookingDto>.Failure(
                AppError.Conflict("booking_not_pending", "Only an unexpired Pending booking request can be withdrawn."));
        }

        booking.Status = BookingStatus.Withdrawn;
        bookingRepository.Update(booking);
        auditService.Record(travelerUserId, "booking.withdrawn", "Booking", booking.Id.ToString("D"), details: new { booking.BookingCode });
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<TravelerBookingDto>.Success(ToTravelerDto(booking, now));
    }

    public async Task<Result<PagedResponse<ProviderBookingDto>>> ListProviderBookingsAsync(
        Guid actorUserId,
        Guid organizationId,
        string? serviceKind,
        string? status,
        DateOnly? fromDate,
        DateOnly? toDate,
        PaginationParams pagination,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pagination);

        var access = await accessGuard.AuthorizeAsync(
            actorUserId,
            organizationId,
            requiredPermission: OrganizationPermissions.BookingReview,
            cancellationToken: cancellationToken);

        if (access.IsFailure)
        {
            return Result<PagedResponse<ProviderBookingDto>>.Failure(access.Error!.Value);
        }

        BookingServiceKind? parsedKind = null;
        if (!string.IsNullOrWhiteSpace(serviceKind))
        {
            if (!Enum.TryParse<BookingServiceKind>(serviceKind, true, out var sk))
            {
                return Result<PagedResponse<ProviderBookingDto>>.Failure(
                    AppError.Validation("invalid_service_kind", "Unknown booking service_kind."));
            }
            parsedKind = sk;
        }

        BookingStatus? parsedStatus = null;
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Enum.TryParse<BookingStatus>(status, true, out var st))
            {
                return Result<PagedResponse<ProviderBookingDto>>.Failure(
                    AppError.Validation("invalid_booking_status", "Unknown booking status."));
            }
            parsedStatus = st;
        }

        var (items, totalCount) = await bookingRepository.ListByOrganizationAsync(
            organizationId,
            parsedKind,
            parsedStatus,
            fromDate,
            toDate,
            pagination.Offset,
            pagination.PageSize,
            cancellationToken);

        var now = clock.UtcNow;
        var dtos = items.Select(b => ToProviderDto(b, now)).ToArray();
        return Result<PagedResponse<ProviderBookingDto>>.Success(
            new PagedResponse<ProviderBookingDto>(dtos, totalCount, pagination.Page, pagination.PageSize));
    }

    public async Task<Result<ProviderBookingDto>> GetProviderBookingAsync(
        Guid actorUserId,
        Guid organizationId,
        Guid bookingId,
        CancellationToken cancellationToken = default)
    {
        var access = await accessGuard.AuthorizeAsync(
            actorUserId,
            organizationId,
            requiredPermission: OrganizationPermissions.BookingReview,
            cancellationToken: cancellationToken);

        if (access.IsFailure)
        {
            return Result<ProviderBookingDto>.Failure(access.Error!.Value);
        }

        var booking = await bookingRepository.GetByIdAsync(bookingId, cancellationToken);
        if (booking is null || booking.OrganizationId != organizationId)
        {
            return Result<ProviderBookingDto>.Failure(
                AppError.NotFound("booking_not_found", "Booking was not found."));
        }

        return Result<ProviderBookingDto>.Success(ToProviderDto(booking, clock.UtcNow));
    }

    public async Task<Result<ProviderBookingDto>> ClaimBookingAsync(
        Guid actorUserId,
        Guid organizationId,
        Guid bookingId,
        CancellationToken cancellationToken = default)
    {
        var access = await accessGuard.AuthorizeAsync(
            actorUserId,
            organizationId,
            requiredPermission: OrganizationPermissions.BookingReview,
            cancellationToken: cancellationToken);

        if (access.IsFailure)
        {
            return Result<ProviderBookingDto>.Failure(access.Error!.Value);
        }

        var booking = await bookingRepository.GetByIdAsync(bookingId, cancellationToken);
        if (booking is null || booking.OrganizationId != organizationId)
        {
            return Result<ProviderBookingDto>.Failure(
                AppError.NotFound("booking_not_found", "Booking was not found."));
        }

        var now = clock.UtcNow;
        if (booking.GetEffectiveStatus(now) != BookingStatus.Pending)
        {
            return Result<ProviderBookingDto>.Failure(
                AppError.Conflict("booking_not_pending", "Only an unexpired Pending booking can be claimed."));
        }

        booking.ClaimedByUserId = actorUserId;
        booking.ClaimedAt = now;
        bookingRepository.Update(booking);
        auditService.Record(actorUserId, "booking.claimed", "Booking", booking.Id.ToString("D"), details: new { booking.BookingCode });
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<ProviderBookingDto>.Success(ToProviderDto(booking, now));
    }

    public Task<Result<ProviderBookingDto>> ConfirmBookingAsync(
        Guid actorUserId,
        Guid organizationId,
        Guid bookingId,
        ProviderBookingDecisionRequest request,
        CancellationToken cancellationToken = default) =>
        DecideBookingAsync(actorUserId, organizationId, bookingId, BookingStatus.Confirmed, request, cancellationToken);

    public Task<Result<ProviderBookingDto>> DeclineBookingAsync(
        Guid actorUserId,
        Guid organizationId,
        Guid bookingId,
        ProviderBookingDecisionRequest request,
        CancellationToken cancellationToken = default) =>
        DecideBookingAsync(actorUserId, organizationId, bookingId, BookingStatus.Declined, request, cancellationToken);

    public async Task<Result<ProviderBookingDto>> ReleaseConfirmedBookingAsync(
        Guid actorUserId,
        Guid organizationId,
        Guid bookingId,
        ProviderBookingDecisionRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var access = await accessGuard.AuthorizeAsync(
            actorUserId,
            organizationId,
            requiredPermission: OrganizationPermissions.BookingReview,
            cancellationToken: cancellationToken);

        if (access.IsFailure)
        {
            return Result<ProviderBookingDto>.Failure(access.Error!.Value);
        }

        var booking = await bookingRepository.GetByIdAsync(bookingId, cancellationToken);
        if (booking is null || booking.OrganizationId != organizationId)
        {
            return Result<ProviderBookingDto>.Failure(
                AppError.NotFound("booking_not_found", "Booking was not found."));
        }

        if (ConcurrencyGuard.Check(booking, request.ExpectedVersion) is { } conflict)
        {
            return Result<ProviderBookingDto>.Failure(conflict);
        }

        if (booking.Status != BookingStatus.Confirmed)
        {
            return Result<ProviderBookingDto>.Failure(
                AppError.Conflict("booking_not_confirmed", "Only a Confirmed booking can be released by the operator."));
        }

        var now = clock.UtcNow;
        booking.Status = BookingStatus.ReleasedByOperator;
        booking.DecidedByUserId = actorUserId;
        booking.DecidedAt = now;
        booking.DecisionReason = CatalogWorkflow.TrimOrNull(request.DecisionReason);
        booking.PrivateOperatorNote = CatalogWorkflow.TrimOrNull(request.PrivateOperatorNote);

        bookingRepository.Update(booking);
        notificationRepository.Add(new Notification
        {
            Id = Guid.NewGuid(),
            RecipientUserId = booking.TravelerUserId,
            OrganizationId = booking.OrganizationId,
            Type = NotificationType.BookingReleased,
            TitleEn = $"Booking released ({booking.BookingCode})",
            TitleMy = $"ဘိုကင်ပယ်ဖျက်ခြင်း ({booking.BookingCode})",
            BodyEn = $"Your confirmed booking {booking.BookingCode} was released by the provider.",
            BodyMy = $"အတည်ပြုထားသော ဘိုကင် {booking.BookingCode} ကို လုပ်ငန်းဘက်မှ ပယ်ဖျက်လိုက်ပါသည်။",
            ReferenceType = "Booking",
            ReferenceId = booking.Id,
            CreatedAt = now
        });

        auditService.Record(actorUserId, "booking.released", "Booking", booking.Id.ToString("D"), details: new { booking.BookingCode, booking.DecisionReason });
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<ProviderBookingDto>.Success(ToProviderDto(booking, now));
    }

    private async Task<Result<ProviderBookingDto>> DecideBookingAsync(
        Guid actorUserId,
        Guid organizationId,
        Guid bookingId,
        BookingStatus targetStatus,
        ProviderBookingDecisionRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var access = await accessGuard.AuthorizeAsync(
            actorUserId,
            organizationId,
            requiredPermission: OrganizationPermissions.BookingReview,
            requireVerifiedOrganization: true,
            cancellationToken: cancellationToken);

        if (access.IsFailure)
        {
            return Result<ProviderBookingDto>.Failure(access.Error!.Value);
        }

        var booking = await bookingRepository.GetByIdAsync(bookingId, cancellationToken);
        if (booking is null || booking.OrganizationId != organizationId)
        {
            return Result<ProviderBookingDto>.Failure(
                AppError.NotFound("booking_not_found", "Booking was not found."));
        }

        if (ConcurrencyGuard.Check(booking, request.ExpectedVersion) is { } conflict)
        {
            return Result<ProviderBookingDto>.Failure(conflict);
        }

        var now = clock.UtcNow;
        if (booking.GetEffectiveStatus(now) != BookingStatus.Pending)
        {
            return Result<ProviderBookingDto>.Failure(
                AppError.Conflict("booking_not_pending", "Only an unexpired Pending booking can be confirmed or declined."));
        }

        if (targetStatus == BookingStatus.Confirmed)
        {
            if (booking.ServiceKind == BookingServiceKind.Accommodation && booking.RoomTypeId.HasValue)
            {
                var room = await hotelRepository.GetRoomTypeByIdAsync(booking.TargetId, booking.RoomTypeId.Value, cancellationToken);
                if (room is null || room.Status != ListingStatus.Published)
                {
                    return Result<ProviderBookingDto>.Failure(
                        AppError.Conflict("room_not_available", "The requested room type is no longer available."));
                }

                var confirmedUnits = await bookingRepository.GetConfirmedRoomUnitsOverlapAsync(
                    booking.TargetId,
                    room.Id,
                    booking.StartDate,
                    booking.EndDate,
                    excludeBookingId: booking.Id,
                    cancellationToken: cancellationToken);

                if (confirmedUnits + booking.UnitsOrPax > room.TotalRooms)
                {
                    var remaining = Math.Max(0, room.TotalRooms - confirmedUnits);
                    var msg = remaining == 0
                        ? $"Cannot confirm booking: all {room.TotalRooms} room(s) of '{room.NameEn}' are already confirmed for overlapping dates."
                        : $"Cannot confirm {booking.UnitsOrPax} room(s): only {remaining} room(s) of '{room.NameEn}' remain available for overlapping dates.";
                    return Result<ProviderBookingDto>.Failure(AppError.Conflict("room_inventory_exceeded", msg));
                }
            }
            else if (booking.ServiceKind == BookingServiceKind.TourGuide)
            {
                var hasOverlap = await bookingRepository.HasConfirmedGuideOverlapAsync(
                    booking.TargetId,
                    booking.StartDate,
                    booking.EndDate,
                    excludeBookingId: booking.Id,
                    cancellationToken: cancellationToken);

                if (hasOverlap)
                {
                    return Result<ProviderBookingDto>.Failure(
                        AppError.Conflict("guide_date_conflict", "Cannot confirm booking: this tour guide already has a confirmed booking during these dates."));
                }
            }
        }

        booking.Status = targetStatus;
        booking.ClaimedByUserId ??= actorUserId;
        booking.ClaimedAt ??= now;
        booking.DecidedByUserId = actorUserId;
        booking.DecidedAt = now;
        booking.DecisionReason = CatalogWorkflow.TrimOrNull(request.DecisionReason);
        booking.PrivateOperatorNote = CatalogWorkflow.TrimOrNull(request.PrivateOperatorNote);

        bookingRepository.Update(booking);

        var isConfirmed = targetStatus == BookingStatus.Confirmed;
        notificationRepository.Add(new Notification
        {
            Id = Guid.NewGuid(),
            RecipientUserId = booking.TravelerUserId,
            OrganizationId = booking.OrganizationId,
            Type = isConfirmed ? NotificationType.BookingConfirmed : NotificationType.BookingDeclined,
            TitleEn = isConfirmed ? $"Booking confirmed ({booking.BookingCode})" : $"Booking declined ({booking.BookingCode})",
            TitleMy = isConfirmed ? $"ဘိုကင်အတည်ပြုပြီး ({booking.BookingCode})" : $"ဘိုကင်ငြင်းပယ်ခံရသည် ({booking.BookingCode})",
            BodyEn = isConfirmed
                ? $"Your booking {booking.BookingCode} has been confirmed by the provider."
                : $"Your booking {booking.BookingCode} was declined by the provider.",
            BodyMy = isConfirmed
                ? $"သင်၏ ဘိုကင် {booking.BookingCode} ကို လုပ်ငန်းမှ အတည်ပြုပြီးပါပြီ။"
                : $"သင်၏ ဘိုကင် {booking.BookingCode} ကို လုပ်ငန်းမှ လက်မခံနိုင်ပါ။",
            ReferenceType = "Booking",
            ReferenceId = booking.Id,
            CreatedAt = now
        });

        emailSender.Enqueue(
            booking.TravelerEmail,
            isConfirmed ? $"Booking Confirmed ({booking.BookingCode})" : $"Booking Update ({booking.BookingCode})",
            isConfirmed
                ? $"Good news! Your booking {booking.BookingCode} has been confirmed."
                : $"Your booking request {booking.BookingCode} could not be accommodated. {booking.DecisionReason}");

        auditService.Record(
            actorUserId,
            isConfirmed ? "booking.confirmed" : "booking.declined",
            "Booking",
            booking.Id.ToString("D"),
            details: new { booking.BookingCode, booking.DecisionReason });

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<ProviderBookingDto>.Success(ToProviderDto(booking, now));
    }

    private async Task<Result<BookingPreviewResponse>> CalculateTermsAsync(
        string rawServiceKind,
        Guid targetId,
        Guid? roomTypeId,
        DateOnly startDate,
        DateOnly endDate,
        int adults,
        int children,
        int unitsOrPax,
        CancellationToken ct)
    {
        if (!Enum.TryParse<BookingServiceKind>(rawServiceKind, ignoreCase: true, out var kind))
        {
            return Result<BookingPreviewResponse>.Failure(
                AppError.Validation("invalid_service_kind", "service_kind must be Accommodation, TourPackage, or TourGuide."));
        }

        var today = DateOnly.FromDateTime(clock.UtcNow.UtcDateTime);
        if (startDate < today || endDate < startDate)
        {
            return Result<BookingPreviewResponse>.Failure(
                AppError.Validation("invalid_dates", "start_date must not be in the past and end_date must be on or after start_date."));
        }

        if (adults < 1 || children < 0 || unitsOrPax < 1)
        {
            return Result<BookingPreviewResponse>.Failure(
                AppError.Validation("invalid_party_size", "adults >= 1, children >= 0, and units_or_pax >= 1 are required."));
        }

        switch (kind)
        {
            case BookingServiceKind.Accommodation:
            {
                if (!roomTypeId.HasValue)
                {
                    return Result<BookingPreviewResponse>.Failure(
                        AppError.Validation("room_type_required", "room_type_id is required for Accommodation bookings."));
                }

                var nights = endDate.DayNumber - startDate.DayNumber;
                if (nights is < 1 or > 30)
                {
                    return Result<BookingPreviewResponse>.Failure(
                        AppError.Validation("invalid_stay_nights", "Accommodation stays must be between 1 and 30 nights."));
                }

                var hotel = await hotelRepository.GetPropertyByIdAsync(targetId, includeRooms: true, ct);
                if (hotel is null || hotel.Status != ListingStatus.Published)
                {
                    return Result<BookingPreviewResponse>.Failure(
                        AppError.NotFound("hotel_not_available", "Published hotel was not found."));
                }

                var orgCheck = await VerifyOrganizationBookableAsync(hotel.OrganizationId, ct);
                if (orgCheck.IsFailure) return Result<BookingPreviewResponse>.Failure(orgCheck.Error!.Value);

                var room = hotel.RoomTypes.FirstOrDefault(r => r.Id == roomTypeId.Value && r.Status == ListingStatus.Published);
                if (room is null)
                {
                    return Result<BookingPreviewResponse>.Failure(
                        AppError.NotFound("room_not_available", "Published room type was not found."));
                }

                if (adults + children > room.MaxGuests * unitsOrPax)
                {
                    return Result<BookingPreviewResponse>.Failure(
                        AppError.Validation("guest_capacity_exceeded", "Selected guests exceed room capacity."));
                }

                var confirmedUnits = await bookingRepository.GetConfirmedRoomUnitsOverlapAsync(
                    targetId,
                    room.Id,
                    startDate,
                    endDate,
                    excludeBookingId: null,
                    cancellationToken: ct);

                if (confirmedUnits + unitsOrPax > room.TotalRooms)
                {
                    var remaining = Math.Max(0, room.TotalRooms - confirmedUnits);
                    var msg = remaining == 0
                        ? $"No rooms of type '{room.NameEn}' are available for the selected dates."
                        : $"Only {remaining} room(s) of type '{room.NameEn}' remain available for the selected dates.";
                    return Result<BookingPreviewResponse>.Failure(
                        AppError.Conflict("room_unavailable", msg));
                }

                var total = room.BasePrice * nights * unitsOrPax;
                var terms = new BookingTermsSnapshotDto(
                    ServiceKind: kind.ToString(),
                    ListingNameEn: hotel.NameEn,
                    ListingNameMy: hotel.NameMy,
                    SubItemNameEn: room.NameEn,
                    SubItemNameMy: room.NameMy,
                    UnitPrice: room.BasePrice,
                    Currency: room.Currency,
                    DurationDaysOrNights: nights,
                    UnitsOrPax: unitsOrPax,
                    TotalAmount: total,
                    CancellationPolicy: hotel.CancellationPolicy);

                return Result<BookingPreviewResponse>.Success(
                    new BookingPreviewResponse(hotel.OrganizationId, hotel.RegionId, terms));
            }

            case BookingServiceKind.TourPackage:
            {
                var pkg = await tourRepository.GetPackageByIdAsync(targetId, ct);
                if (pkg is null || pkg.Status != ListingStatus.Published)
                {
                    return Result<BookingPreviewResponse>.Failure(
                        AppError.NotFound("tour_package_not_available", "Published tour package was not found."));
                }

                var orgCheck = await VerifyOrganizationBookableAsync(pkg.OrganizationId, ct);
                if (orgCheck.IsFailure) return Result<BookingPreviewResponse>.Failure(orgCheck.Error!.Value);

                var pax = adults + children;
                if (pax < pkg.MinPax || pax > pkg.MaxPax)
                {
                    return Result<BookingPreviewResponse>.Failure(
                        AppError.Validation("pax_out_of_range", $"Passenger count must be between {pkg.MinPax} and {pkg.MaxPax}."));
                }

                var multiplier = pkg.PriceBasis == TourPriceBasis.PerPerson ? pax : 1;
                var total = pkg.PriceAmount * multiplier;
                var terms = new BookingTermsSnapshotDto(
                    ServiceKind: kind.ToString(),
                    ListingNameEn: pkg.NameEn,
                    ListingNameMy: pkg.NameMy,
                    SubItemNameEn: null,
                    SubItemNameMy: null,
                    UnitPrice: pkg.PriceAmount,
                    Currency: pkg.Currency,
                    DurationDaysOrNights: pkg.DurationDays,
                    UnitsOrPax: pax,
                    TotalAmount: total,
                    CancellationPolicy: null);

                return Result<BookingPreviewResponse>.Success(
                    new BookingPreviewResponse(pkg.OrganizationId, pkg.RegionId, terms));
            }

            case BookingServiceKind.TourGuide:
            {
                var days = (endDate.DayNumber - startDate.DayNumber) + 1;
                if (days is < 1 or > 30)
                {
                    return Result<BookingPreviewResponse>.Failure(
                        AppError.Validation("invalid_guide_days", "Guide bookings must be between 1 and 30 days."));
                }

                var guide = await guideRepository.GetByIdAsync(targetId, ct);
                if (guide is null || guide.Status != ListingStatus.Published)
                {
                    return Result<BookingPreviewResponse>.Failure(
                        AppError.NotFound("guide_not_available", "Published guide was not found."));
                }

                var orgCheck = await VerifyOrganizationBookableAsync(guide.OrganizationId, ct);
                if (orgCheck.IsFailure) return Result<BookingPreviewResponse>.Failure(orgCheck.Error!.Value);

                var guideBusy = await bookingRepository.HasConfirmedGuideOverlapAsync(
                    targetId,
                    startDate,
                    endDate,
                    excludeBookingId: null,
                    cancellationToken: ct);

                if (guideBusy)
                {
                    return Result<BookingPreviewResponse>.Failure(
                        AppError.Conflict("guide_unavailable", "This tour guide is already booked during the selected dates."));
                }

                var total = guide.DailyRate * days;
                var terms = new BookingTermsSnapshotDto(
                    ServiceKind: kind.ToString(),
                    ListingNameEn: guide.NameEn,
                    ListingNameMy: guide.NameMy,
                    SubItemNameEn: null,
                    SubItemNameMy: null,
                    UnitPrice: guide.DailyRate,
                    Currency: guide.Currency,
                    DurationDaysOrNights: days,
                    UnitsOrPax: adults + children,
                    TotalAmount: total,
                    CancellationPolicy: null);

                return Result<BookingPreviewResponse>.Success(
                    new BookingPreviewResponse(guide.OrganizationId, guide.RegionId, terms));
            }

            default:
                return Result<BookingPreviewResponse>.Failure(
                    AppError.Validation("unsupported_service_kind", "Unsupported booking service kind."));
        }
    }

    private async Task<Result> VerifyOrganizationBookableAsync(Guid organizationId, CancellationToken ct)
    {
        var org = await organizationRepository.GetByIdAsync(organizationId, ct);
        if (org is null || org.Status != OrganizationStatus.Verified || !org.ManualBookingEnabled)
        {
            return Result.Failure(
                AppError.Conflict("booking_disabled_for_provider", "This provider is not currently accepting manual booking requests."));
        }

        return Result.Success();
    }

    private static string GenerateBookingCode(DateTimeOffset now)
    {
        Span<byte> random = stackalloc byte[4];
        RandomNumberGenerator.Fill(random);
        var suffix = Convert.ToHexString(random);
        return string.Create(CultureInfo.InvariantCulture, $"BK-{now:yyyyMMdd}-{suffix}");
    }

    private static TravelerBookingDto ToTravelerDto(Booking b, DateTimeOffset now) =>
        new(
            Id: b.Id,
            BookingCode: b.BookingCode,
            OrganizationId: b.OrganizationId,
            ServiceKind: b.ServiceKind.ToString(),
            TargetId: b.TargetId,
            RoomTypeId: b.RoomTypeId,
            Status: b.GetEffectiveStatus(now).ToString(),
            StartDate: b.StartDate,
            EndDate: b.EndDate,
            Adults: b.Adults,
            Children: b.Children,
            UnitsOrPax: b.UnitsOrPax,
            UnitPrice: b.UnitPrice,
            TotalAmount: b.TotalAmount,
            Currency: b.Currency,
            Terms: CatalogMappings.DeserializeOrDefault<BookingTermsSnapshotDto>(b.TermsSnapshotJson),
            TravelerEmail: b.TravelerEmail,
            TravelerPhone: b.TravelerPhone,
            TravelerNote: b.TravelerNote,
            DecisionReason: b.DecisionReason,
            ExpiresAt: b.ExpiresAt,
            DecidedAt: b.DecidedAt,
            Version: b.Version,
            CreatedAt: b.CreatedAt);

    private static ProviderBookingDto ToProviderDto(Booking b, DateTimeOffset now) =>
        new(
            Id: b.Id,
            BookingCode: b.BookingCode,
            TravelerUserId: b.TravelerUserId,
            OrganizationId: b.OrganizationId,
            ServiceKind: b.ServiceKind.ToString(),
            TargetId: b.TargetId,
            RoomTypeId: b.RoomTypeId,
            Status: b.GetEffectiveStatus(now).ToString(),
            StartDate: b.StartDate,
            EndDate: b.EndDate,
            Adults: b.Adults,
            Children: b.Children,
            UnitsOrPax: b.UnitsOrPax,
            UnitPrice: b.UnitPrice,
            TotalAmount: b.TotalAmount,
            Currency: b.Currency,
            Terms: CatalogMappings.DeserializeOrDefault<BookingTermsSnapshotDto>(b.TermsSnapshotJson),
            TravelerEmail: b.TravelerEmail,
            TravelerPhone: b.TravelerPhone,
            TravelerNote: b.TravelerNote,
            ClaimedByUserId: b.ClaimedByUserId,
            ClaimedAt: b.ClaimedAt,
            DecidedByUserId: b.DecidedByUserId,
            DecidedAt: b.DecidedAt,
            DecisionReason: b.DecisionReason,
            PrivateOperatorNote: b.PrivateOperatorNote,
            ExpiresAt: b.ExpiresAt,
            Version: b.Version,
            CreatedAt: b.CreatedAt);
}
