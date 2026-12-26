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
[Route("api/v1/provider/organizations/{organizationId:guid}/ground-transport")]
public sealed class ProviderGroundTransportController(
    IProviderGroundTransportService service,
    ICurrentUser currentUser) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(Guid organizationId, CancellationToken ct) =>
        (await service.ListAsync(currentUser.UserId, organizationId, ct)).ToActionResult(this);

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid organizationId, Guid id, CancellationToken ct) =>
        (await service.GetAsync(currentUser.UserId, organizationId, id, ct)).ToActionResult(this);

    [HttpPost]
    public async Task<IActionResult> Create(Guid organizationId, [FromBody] WriteGroundTransportListingRequest request, CancellationToken ct) =>
        (await service.CreateAsync(currentUser.UserId, organizationId, request, ct))
            .ToCreatedResult(this, x => $"/api/v1/provider/organizations/{organizationId}/ground-transport/{x.Id}", "Ground transport listing created successfully.");

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid organizationId, Guid id, [FromBody] WriteGroundTransportListingRequest request, CancellationToken ct) =>
        (await service.UpdateAsync(currentUser.UserId, organizationId, id, request, ct)).ToActionResult(this, "Ground transport listing saved successfully.");

    [HttpPost("{id:guid}/submit")]
    public async Task<IActionResult> Submit(Guid organizationId, Guid id, CancellationToken ct) =>
        (await service.SubmitAsync(currentUser.UserId, organizationId, id, ct)).ToActionResult(this, "Ground transport listing submitted to the Ministry review queue.");

    [HttpPost("{id:guid}/withdraw")]
    public async Task<IActionResult> Withdraw(Guid organizationId, Guid id, CancellationToken ct) =>
        (await service.WithdrawAsync(currentUser.UserId, organizationId, id, ct)).ToActionResult(this, "Ground transport listing returned to Draft.");
}
