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
[Route("api/v1/provider/organizations/{organizationId:guid}")]
public sealed class ProviderSpecialtyCatalogController(
    IProviderSpecialtyCatalogService service,
    ICurrentUser currentUser) : ControllerBase
{
    // Dining
    [HttpGet("dining")]
    public async Task<IActionResult> ListDining(Guid organizationId, CancellationToken ct) =>
        (await service.ListDiningAsync(currentUser.UserId, organizationId, ct)).ToActionResult(this);

    [HttpPost("dining")]
    public async Task<IActionResult> CreateDining(Guid organizationId, [FromBody] WriteDiningListingRequest req, CancellationToken ct) =>
        (await service.CreateDiningAsync(currentUser.UserId, organizationId, req, ct))
            .ToCreatedResult(this, x => $"/api/v1/provider/organizations/{organizationId}/dining/{x.Id}");

    [HttpPut("dining/{id:guid}")]
    public async Task<IActionResult> UpdateDining(Guid organizationId, Guid id, [FromBody] WriteDiningListingRequest req, CancellationToken ct) =>
        (await service.UpdateDiningAsync(currentUser.UserId, organizationId, id, req, ct)).ToActionResult(this);

    [HttpPost("dining/{id:guid}/submit")]
    public async Task<IActionResult> SubmitDining(Guid organizationId, Guid id, CancellationToken ct) =>
        (await service.SubmitDiningAsync(currentUser.UserId, organizationId, id, ct)).ToActionResult(this);

    // Wellness
    [HttpGet("wellness")]
    public async Task<IActionResult> ListWellness(Guid organizationId, CancellationToken ct) =>
        (await service.ListWellnessAsync(currentUser.UserId, organizationId, ct)).ToActionResult(this);

    [HttpPost("wellness")]
    public async Task<IActionResult> CreateWellness(Guid organizationId, [FromBody] WriteWellnessListingRequest req, CancellationToken ct) =>
        (await service.CreateWellnessAsync(currentUser.UserId, organizationId, req, ct))
            .ToCreatedResult(this, x => $"/api/v1/provider/organizations/{organizationId}/wellness/{x.Id}");

    [HttpPut("wellness/{id:guid}")]
    public async Task<IActionResult> UpdateWellness(Guid organizationId, Guid id, [FromBody] WriteWellnessListingRequest req, CancellationToken ct) =>
        (await service.UpdateWellnessAsync(currentUser.UserId, organizationId, id, req, ct)).ToActionResult(this);

    [HttpPost("wellness/{id:guid}/submit")]
    public async Task<IActionResult> SubmitWellness(Guid organizationId, Guid id, CancellationToken ct) =>
        (await service.SubmitWellnessAsync(currentUser.UserId, organizationId, id, ct)).ToActionResult(this);

    // Nightlife
    [HttpGet("nightlife")]
    public async Task<IActionResult> ListNightlife(Guid organizationId, CancellationToken ct) =>
        (await service.ListNightlifeAsync(currentUser.UserId, organizationId, ct)).ToActionResult(this);

    [HttpPost("nightlife")]
    public async Task<IActionResult> CreateNightlife(Guid organizationId, [FromBody] WriteNightlifeListingRequest req, CancellationToken ct) =>
        (await service.CreateNightlifeAsync(currentUser.UserId, organizationId, req, ct))
            .ToCreatedResult(this, x => $"/api/v1/provider/organizations/{organizationId}/nightlife/{x.Id}");

    [HttpPut("nightlife/{id:guid}")]
    public async Task<IActionResult> UpdateNightlife(Guid organizationId, Guid id, [FromBody] WriteNightlifeListingRequest req, CancellationToken ct) =>
        (await service.UpdateNightlifeAsync(currentUser.UserId, organizationId, id, req, ct)).ToActionResult(this);

    [HttpPost("nightlife/{id:guid}/submit")]
    public async Task<IActionResult> SubmitNightlife(Guid organizationId, Guid id, CancellationToken ct) =>
        (await service.SubmitNightlifeAsync(currentUser.UserId, organizationId, id, ct)).ToActionResult(this);

    // GroundTransport
    [HttpGet("ground-transport")]
    public async Task<IActionResult> ListGroundTransport(Guid organizationId, CancellationToken ct) =>
        (await service.ListGroundTransportAsync(currentUser.UserId, organizationId, ct)).ToActionResult(this);

    [HttpPost("ground-transport")]
    public async Task<IActionResult> CreateGroundTransport(Guid organizationId, [FromBody] WriteGroundTransportListingRequest req, CancellationToken ct) =>
        (await service.CreateGroundTransportAsync(currentUser.UserId, organizationId, req, ct))
            .ToCreatedResult(this, x => $"/api/v1/provider/organizations/{organizationId}/ground-transport/{x.Id}");

    [HttpPut("ground-transport/{id:guid}")]
    public async Task<IActionResult> UpdateGroundTransport(Guid organizationId, Guid id, [FromBody] WriteGroundTransportListingRequest req, CancellationToken ct) =>
        (await service.UpdateGroundTransportAsync(currentUser.UserId, organizationId, id, req, ct)).ToActionResult(this);

    [HttpPost("ground-transport/{id:guid}/submit")]
    public async Task<IActionResult> SubmitGroundTransport(Guid organizationId, Guid id, CancellationToken ct) =>
        (await service.SubmitGroundTransportAsync(currentUser.UserId, organizationId, id, ct)).ToActionResult(this);

    // Retail
    [HttpGet("retail")]
    public async Task<IActionResult> ListRetail(Guid organizationId, CancellationToken ct) =>
        (await service.ListRetailAsync(currentUser.UserId, organizationId, ct)).ToActionResult(this);

    [HttpPost("retail")]
    public async Task<IActionResult> CreateRetail(Guid organizationId, [FromBody] WriteRetailListingRequest req, CancellationToken ct) =>
        (await service.CreateRetailAsync(currentUser.UserId, organizationId, req, ct))
            .ToCreatedResult(this, x => $"/api/v1/provider/organizations/{organizationId}/retail/{x.Id}");

    [HttpPut("retail/{id:guid}")]
    public async Task<IActionResult> UpdateRetail(Guid organizationId, Guid id, [FromBody] WriteRetailListingRequest req, CancellationToken ct) =>
        (await service.UpdateRetailAsync(currentUser.UserId, organizationId, id, req, ct)).ToActionResult(this);

    [HttpPost("retail/{id:guid}/submit")]
    public async Task<IActionResult> SubmitRetail(Guid organizationId, Guid id, CancellationToken ct) =>
        (await service.SubmitRetailAsync(currentUser.UserId, organizationId, id, ct)).ToActionResult(this);

    // EventOrganizer
    [HttpGet("event-organizers")]
    public async Task<IActionResult> ListEventOrganizers(Guid organizationId, CancellationToken ct) =>
        (await service.ListEventOrganizersAsync(currentUser.UserId, organizationId, ct)).ToActionResult(this);

    [HttpPost("event-organizers")]
    public async Task<IActionResult> CreateEventOrganizer(Guid organizationId, [FromBody] WriteEventOrganizerListingRequest req, CancellationToken ct) =>
        (await service.CreateEventOrganizerAsync(currentUser.UserId, organizationId, req, ct))
            .ToCreatedResult(this, x => $"/api/v1/provider/organizations/{organizationId}/event-organizers/{x.Id}");

    [HttpPut("event-organizers/{id:guid}")]
    public async Task<IActionResult> UpdateEventOrganizer(Guid organizationId, Guid id, [FromBody] WriteEventOrganizerListingRequest req, CancellationToken ct) =>
        (await service.UpdateEventOrganizerAsync(currentUser.UserId, organizationId, id, req, ct)).ToActionResult(this);

    [HttpPost("event-organizers/{id:guid}/submit")]
    public async Task<IActionResult> SubmitEventOrganizer(Guid organizationId, Guid id, CancellationToken ct) =>
        (await service.SubmitEventOrganizerAsync(currentUser.UserId, organizationId, id, ct)).ToActionResult(this);
}
