using Idtp.Controller.Extensions;
using Idtp.Controller.Filters;
using Idtp.Service.Common.Interfaces;
using Idtp.Service.Dtos.Catalog;
using Idtp.Service.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Idtp.Controller.Controllers;

[ApiController]
[Authorize]
[Idempotent]
[Route("api/v1/provider/organizations/{organizationId:guid}/hotels")]
public sealed class ProviderHotelsController(
    IProviderHotelService hotelService,
    ICurrentUser currentUser) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<PropertyDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListHotels(Guid organizationId, CancellationToken cancellationToken)
    {
        var result = await hotelService.ListHotelsAsync(currentUser.UserId, organizationId, cancellationToken);
        return result.ToActionResult(this);
    }

    [HttpGet("{propertyId:guid}")]
    [ProducesResponseType(typeof(PropertyDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetHotel(
        Guid organizationId,
        Guid propertyId,
        CancellationToken cancellationToken)
    {
        var result = await hotelService.GetHotelAsync(currentUser.UserId, organizationId, propertyId, cancellationToken);
        return result.ToActionResult(this);
    }

    [HttpPost]
    [ProducesResponseType(typeof(PropertyDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> CreateHotel(
        Guid organizationId,
        [FromBody] WritePropertyRequest request,
        CancellationToken cancellationToken)
    {
        var result = await hotelService.CreateHotelAsync(currentUser.UserId, organizationId, request, cancellationToken);
        return result.ToCreatedResult(this, created => $"/api/v1/provider/organizations/{organizationId}/hotels/{created.Id}", "Accommodation property created successfully.");
    }

    [HttpPut("{propertyId:guid}")]
    [ProducesResponseType(typeof(PropertyDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateHotel(
        Guid organizationId,
        Guid propertyId,
        [FromBody] WritePropertyRequest request,
        CancellationToken cancellationToken)
    {
        var result = await hotelService.UpdateHotelAsync(currentUser.UserId, organizationId, propertyId, request, cancellationToken);
        return result.ToActionResult(this, "Accommodation property updated successfully.");
    }

    [HttpPost("{propertyId:guid}/submit")]
    [ProducesResponseType(typeof(PropertyDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> SubmitHotel(
        Guid organizationId,
        Guid propertyId,
        CancellationToken cancellationToken)
    {
        var result = await hotelService.SubmitHotelAsync(currentUser.UserId, organizationId, propertyId, cancellationToken);
        return result.ToActionResult(this, "Accommodation property submitted to the Ministry review queue.");
    }

    [HttpPost("{propertyId:guid}/withdraw")]
    [ProducesResponseType(typeof(PropertyDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> WithdrawHotel(
        Guid organizationId,
        Guid propertyId,
        CancellationToken cancellationToken)
    {
        var result = await hotelService.WithdrawHotelAsync(currentUser.UserId, organizationId, propertyId, cancellationToken);
        return result.ToActionResult(this, "Accommodation property returned to Draft.");
    }

    [HttpPost("{propertyId:guid}/rooms")]
    [ProducesResponseType(typeof(RoomTypeDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateRoomType(
        Guid organizationId,
        Guid propertyId,
        [FromBody] WriteRoomTypeRequest request,
        CancellationToken cancellationToken)
    {
        var result = await hotelService.CreateRoomTypeAsync(currentUser.UserId, organizationId, propertyId, request, cancellationToken);
        return result.ToCreatedResult(this, created => $"/api/v1/provider/organizations/{organizationId}/hotels/{propertyId}/rooms/{created.Id}", "Room type added successfully.");
    }

    [HttpPut("{propertyId:guid}/rooms/{roomTypeId:guid}")]
    [ProducesResponseType(typeof(RoomTypeDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateRoomType(
        Guid organizationId,
        Guid propertyId,
        Guid roomTypeId,
        [FromBody] WriteRoomTypeRequest request,
        CancellationToken cancellationToken)
    {
        var result = await hotelService.UpdateRoomTypeAsync(
            currentUser.UserId,
            organizationId,
            propertyId,
            roomTypeId,
            request,
            cancellationToken);

        return result.ToActionResult(this, "Room type updated successfully.");
    }

    [HttpDelete("{propertyId:guid}/rooms/{roomTypeId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteRoomType(
        Guid organizationId,
        Guid propertyId,
        Guid roomTypeId,
        CancellationToken cancellationToken)
    {
        var result = await hotelService.DeleteRoomTypeAsync(currentUser.UserId, organizationId, propertyId, roomTypeId, cancellationToken);
        return result.ToActionResult(this, "Room type removed successfully.");
    }
}
