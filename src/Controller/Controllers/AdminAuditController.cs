using Idtp.Controller.Authentication;
using Idtp.Controller.Extensions;
using Idtp.Entity.Enums;
using Idtp.Service.Common.Models;
using Idtp.Service.Dtos.Reports;
using Idtp.Service.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;

namespace Idtp.Controller.Controllers;

[ApiController]
[Route("api/v1/admin/audit")]
[RequirePermission(PlatformPermissions.AuditView)]
public sealed class AdminAuditController(IAuditService auditService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<AuditLogDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListAuditLogs(
        [FromQuery(Name = "actor_user_id")] Guid? actorUserId,
        [FromQuery] string? action,
        [FromQuery(Name = "entity_type")] string? entityType,
        [FromQuery(Name = "from_utc")] DateTimeOffset? fromUtc,
        [FromQuery(Name = "to_utc")] DateTimeOffset? toUtc,
        [FromQuery] int? page,
        [FromQuery(Name = "page_size")] int? pageSize,
        CancellationToken cancellationToken)
    {
        var result = await auditService.ListAsync(
            actorUserId,
            action,
            entityType,
            fromUtc,
            toUtc,
            new PaginationParams(page, pageSize),
            cancellationToken);

        return result.ToActionResult(this);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(AuditLogDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await auditService.GetByIdAsync(id, cancellationToken);
        return result.ToActionResult(this);
    }

    [HttpGet("export.csv")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ExportCsv(
        [FromQuery(Name = "from_utc")] DateTimeOffset fromUtc,
        [FromQuery(Name = "to_utc")] DateTimeOffset toUtc,
        [FromQuery(Name = "actor_user_id")] Guid? actorUserId = null,
        [FromQuery] string? action = null,
        [FromQuery(Name = "entity_type")] string? entityType = null,
        CancellationToken cancellationToken = default)
    {
        var result = await auditService.ExportCsvAsync(actorUserId, action, entityType, fromUtc, toUtc, cancellationToken);
        if (result.IsFailure)
        {
            return result.ToActionResult(this);
        }

        return File(result.Value!.Content, "text/csv; charset=utf-8", result.Value.FileName);
    }
}
