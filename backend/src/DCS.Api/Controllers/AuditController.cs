using DCS.Api.Authorization;
using DCS.Application.Audit.Queries.ExportAuditLog;
using DCS.Application.Audit.Queries.GetAuditLog;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DCS.Api.Controllers;

[ApiController]
[Route("api/v1/audit")]
[Authorize]
public class AuditController : ControllerBase
{
    private readonly IMediator _mediator;

    public AuditController(IMediator mediator) => _mediator = mediator;

    /// <summary>GET /api/v1/audit — paginated query with optional filters.</summary>
    [HttpGet]
    [Authorize(Policy = Policies.CanViewAuditLog)]
    public async Task<IActionResult> GetAuditLog(
        [FromQuery] Guid?   documentId,
        [FromQuery] Guid?   actorId,
        [FromQuery] string? actionType,
        [FromQuery] string? resourceType,
        [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to,
        [FromQuery] int     page     = 1,
        [FromQuery] int     pageSize = 50,
        [FromQuery] string  sortDir  = "desc",
        CancellationToken   ct       = default)
    {
        var result = await _mediator.Send(new GetAuditLogQuery(
            documentId, actorId, actionType, resourceType, from, to,
            page, pageSize, sortDir), ct);

        return Ok(result);
    }

    /// <summary>GET /api/v1/audit/export — streaming CSV download.</summary>
    [HttpGet("export")]
    [Authorize(Policy = Policies.CanExportAuditLog)]
    public async Task<IActionResult> ExportAuditLog(
        [FromQuery] Guid?   documentId,
        [FromQuery] Guid?   actorId,
        [FromQuery] string? actionType,
        [FromQuery] string? resourceType,
        [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to,
        CancellationToken   ct = default)
    {
        var result = await _mediator.Send(new ExportAuditLogQuery(
            documentId, actorId, actionType, resourceType, from, to), ct);

        return File(result.CsvStream, "text/csv", result.FileName);
    }
}
