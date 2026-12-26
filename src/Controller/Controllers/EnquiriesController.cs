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
public sealed class EnquiriesController(
    IEnquiryService enquiryService,
    ICurrentUser currentUser) : ControllerBase
{
    [HttpPost("api/v1/enquiries")]
    [Idempotent(Required = true)]
    [EnableRateLimiting(RateLimitPolicies.PublicWrite)]
    [ProducesResponseType(typeof(TravelerEnquiryDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CreateEnquiry(
        [FromBody] CreateEnquiryRequest request,
        CancellationToken cancellationToken)
    {
        var result = await enquiryService.CreateEnquiryAsync(currentUser.UserId, request, cancellationToken);
        return result.ToCreatedResult(this, created => $"/api/v1/enquiries/me/{created.Id}", "Enquiry sent to the provider successfully.");
    }

    [HttpGet("api/v1/enquiries/me")]
    [ProducesResponseType(typeof(PagedResponse<TravelerEnquiryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListMyEnquiries(
        [FromQuery] string? status,
        [FromQuery] int? page,
        [FromQuery(Name = "page_size")] int? pageSize,
        CancellationToken cancellationToken)
    {
        var result = await enquiryService.ListMyEnquiriesAsync(
            currentUser.UserId,
            status,
            new PaginationParams(page, pageSize),
            cancellationToken);

        return result.ToActionResult(this);
    }

    [HttpGet("api/v1/enquiries/me/{enquiryId:guid}")]
    [ProducesResponseType(typeof(TravelerEnquiryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetMyEnquiry(Guid enquiryId, CancellationToken cancellationToken)
    {
        var result = await enquiryService.GetMyEnquiryAsync(currentUser.UserId, enquiryId, cancellationToken);
        return result.ToActionResult(this);
    }

    [HttpGet("api/v1/provider/organizations/{organizationId:guid}/enquiries")]
    [ProducesResponseType(typeof(PagedResponse<ProviderEnquiryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListProviderEnquiries(
        Guid organizationId,
        [FromQuery] string? status,
        [FromQuery] int? page,
        [FromQuery(Name = "page_size")] int? pageSize,
        CancellationToken cancellationToken)
    {
        var result = await enquiryService.ListProviderEnquiriesAsync(
            currentUser.UserId,
            organizationId,
            status,
            new PaginationParams(page, pageSize),
            cancellationToken);

        return result.ToActionResult(this);
    }

    [HttpPost("api/v1/provider/organizations/{organizationId:guid}/enquiries/{enquiryId:guid}/reply")]
    [ProducesResponseType(typeof(ProviderEnquiryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ReplyEnquiry(
        Guid organizationId,
        Guid enquiryId,
        [FromBody] ReplyEnquiryRequest request,
        CancellationToken cancellationToken)
    {
        var result = await enquiryService.ReplyEnquiryAsync(
            currentUser.UserId,
            organizationId,
            enquiryId,
            request,
            cancellationToken);

        return result.ToActionResult(this, "Reply sent to traveler successfully.");
    }
}
