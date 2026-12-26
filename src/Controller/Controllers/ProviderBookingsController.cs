using Idtp.Controller.Extensions;
using Idtp.Controller.Filters;
using Idtp.Service.Common.Interfaces;
using Idtp.Service.Common.Models;
using Idtp.Service.Dtos.Bookings;
using Idtp.Service.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Idtp.Controller.Controllers;

[ApiController]
[Authorize]
[Idempotent]
[Route("api/v1/provider/organizations/{organizationId:guid}/bookings")]
public sealed class ProviderBookingsController(
    IBookingService bookingService,
    ICurrentUser currentUser) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<ProviderBookingDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListBookings(
        Guid organizationId,
        [FromQuery(Name = "service_kind")] string? serviceKind,
        [FromQuery] string? status,
        [FromQuery(Name = "from_date")] DateOnly? fromDate,
        [FromQuery(Name = "to_date")] DateOnly? toDate,
        [FromQuery] int? page,
        [FromQuery(Name = "page_size")] int? pageSize,
        CancellationToken cancellationToken)
    {
        var result = await bookingService.ListProviderBookingsAsync(
            currentUser.UserId,
            organizationId,
            serviceKind,
            status,
            fromDate,
            toDate,
            new PaginationParams(page, pageSize),
            cancellationToken);

        return result.ToActionResult(this);
    }

    [HttpGet("{bookingId:guid}")]
    [ProducesResponseType(typeof(ProviderBookingDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetBooking(
        Guid organizationId,
        Guid bookingId,
        CancellationToken cancellationToken)
    {
        var result = await bookingService.GetProviderBookingAsync(currentUser.UserId, organizationId, bookingId, cancellationToken);
        return result.ToActionResult(this);
    }

    [HttpPost("{bookingId:guid}/claim")]
    [ProducesResponseType(typeof(ProviderBookingDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ClaimBooking(
        Guid organizationId,
        Guid bookingId,
        CancellationToken cancellationToken)
    {
        var result = await bookingService.ClaimBookingAsync(currentUser.UserId, organizationId, bookingId, cancellationToken);
        return result.ToActionResult(this, "Booking request claimed for review.");
    }

    [HttpPost("{bookingId:guid}/confirm")]
    [ProducesResponseType(typeof(ProviderBookingDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ConfirmBooking(
        Guid organizationId,
        Guid bookingId,
        [FromBody] ProviderBookingDecisionRequest request,
        CancellationToken cancellationToken)
    {
        var result = await bookingService.ConfirmBookingAsync(currentUser.UserId, organizationId, bookingId, request, cancellationToken);
        return result.ToActionResult(this, "Booking request confirmed successfully.");
    }

    [HttpPost("{bookingId:guid}/decline")]
    [ProducesResponseType(typeof(ProviderBookingDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeclineBooking(
        Guid organizationId,
        Guid bookingId,
        [FromBody] ProviderBookingDecisionRequest request,
        CancellationToken cancellationToken)
    {
        var result = await bookingService.DeclineBookingAsync(currentUser.UserId, organizationId, bookingId, request, cancellationToken);
        return result.ToActionResult(this, "Booking request declined.");
    }

    [HttpPost("{bookingId:guid}/release")]
    [ProducesResponseType(typeof(ProviderBookingDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ReleaseBooking(
        Guid organizationId,
        Guid bookingId,
        [FromBody] ProviderBookingDecisionRequest request,
        CancellationToken cancellationToken)
    {
        var result = await bookingService.ReleaseConfirmedBookingAsync(currentUser.UserId, organizationId, bookingId, request, cancellationToken);
        return result.ToActionResult(this, "Confirmed booking released.");
    }
}
