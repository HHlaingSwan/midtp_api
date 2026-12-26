using Idtp.Controller.Extensions;
using Idtp.Controller.Filters;
using Idtp.Controller.Options;
using Idtp.Service.Common.Interfaces;
using Idtp.Service.Common.Models;
using Idtp.Service.Dtos.Bookings;
using Idtp.Service.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Idtp.Controller.Controllers;

[ApiController]
[Authorize]
[Idempotent]
[Route("api/v1/bookings")]
public sealed class BookingsController(
    IBookingService bookingService,
    ICurrentUser currentUser) : ControllerBase
{
    [HttpPost("preview")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.PublicWrite)]
    [ProducesResponseType(typeof(BookingPreviewResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Preview(
        [FromBody] BookingPreviewRequest request,
        CancellationToken cancellationToken)
    {
        var result = await bookingService.PreviewAsync(request, cancellationToken);
        return result.ToActionResult(this);
    }

    [HttpPost]
    [Idempotent(Required = true)]
    [EnableRateLimiting(RateLimitPolicies.PublicWrite)]
    [ProducesResponseType(typeof(TravelerBookingDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateBooking(
        [FromBody] CreateBookingRequest request,
        CancellationToken cancellationToken)
    {
        var result = await bookingService.CreateBookingAsync(currentUser.UserId, request, cancellationToken);
        return result.ToCreatedResult(this, created => $"/api/v1/bookings/me/{created.Id}", "Booking request submitted successfully. The provider has 48 hours to respond.");
    }

    [HttpGet("me")]
    [ProducesResponseType(typeof(PagedResponse<TravelerBookingDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListMyBookings(
        [FromQuery] string? status,
        [FromQuery] int? page,
        [FromQuery(Name = "page_size")] int? pageSize,
        CancellationToken cancellationToken)
    {
        var result = await bookingService.ListMyBookingsAsync(
            currentUser.UserId,
            status,
            new PaginationParams(page, pageSize),
            cancellationToken);

        return result.ToActionResult(this);
    }

    [HttpGet("me/{bookingId:guid}")]
    [ProducesResponseType(typeof(TravelerBookingDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetMyBooking(Guid bookingId, CancellationToken cancellationToken)
    {
        var result = await bookingService.GetMyBookingAsync(currentUser.UserId, bookingId, cancellationToken);
        return result.ToActionResult(this);
    }

    [HttpPost("me/{bookingId:guid}/withdraw")]
    [ProducesResponseType(typeof(TravelerBookingDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> WithdrawMyBooking(Guid bookingId, CancellationToken cancellationToken)
    {
        var result = await bookingService.WithdrawMyBookingAsync(currentUser.UserId, bookingId, cancellationToken);
        return result.ToActionResult(this, "Booking request withdrawn successfully.");
    }
}
