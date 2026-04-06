using DCS.Api.Authorization;
using DCS.Application.Common.Exceptions;
using DCS.Application.Documents.Commands.CreateDocument;
using DCS.Application.Documents.Commands.DeleteDocument;
using DCS.Application.Documents.Commands.UpdateDocument;
using DCS.Application.Documents.DTOs;
using DCS.Application.Documents.Queries.GetDocumentById;
using DCS.Application.Documents.Queries.GetDocuments;
using DCS.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DCS.Api.Controllers;

[ApiController]
[Route("api/v1/documents")]
[Authorize]
[Produces("application/json")]
public class DocumentsController : ControllerBase
{
    private readonly IMediator _mediator;

    public DocumentsController(IMediator mediator) => _mediator = mediator;

    /// <summary>POST /api/v1/documents — create a new document in Draft state.</summary>
    [HttpPost]
    [Authorize(Policy = Policies.CanCreateDocument)]
    [ProducesResponseType(typeof(DocumentDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create([FromBody] CreateDocumentRequest request, CancellationToken ct)
    {
        try
        {
            var command = new CreateDocumentCommand(
                request.DocumentCode,
                request.Title,
                request.CategoryId,
                request.DepartmentId,
                request.ConfidentialityLevel,
                request.EffectiveDate,
                request.ReviewDueDate,
                request.RetentionMonths,
                request.Tags ?? []);

            var doc = await _mediator.Send(command, ct);
            return CreatedAtAction(nameof(GetById), new { id = doc.Id }, doc);
        }
        catch (ConflictException ex)
        {
            return Conflict(new { error = ex.Message });
        }
    }

    /// <summary>GET /api/v1/documents — paginated list with filtering.</summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> List(
        [FromQuery] string? q,
        [FromQuery] string? state,
        [FromQuery] Guid? categoryId,
        [FromQuery] Guid? departmentId,
        [FromQuery] Guid? ownerId,
        [FromQuery] string? confidentialityLevel,
        [FromQuery] DateOnly? effectiveDateFrom,
        [FromQuery] DateOnly? effectiveDateTo,
        [FromQuery] DateOnly? reviewDueDateFrom,
        [FromQuery] DateOnly? reviewDueDateTo,
        [FromQuery] string? storageProvider,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        [FromQuery] string sortBy = "updatedAt",
        [FromQuery] string sortDir = "desc",
        CancellationToken ct = default)
    {
        DocumentState? stateEnum = state is not null && Enum.TryParse<DocumentState>(state, true, out var s) ? s : null;
        StorageProvider? providerEnum = storageProvider is not null && Enum.TryParse<StorageProvider>(storageProvider, true, out var p) ? p : null;

        var query = new GetDocumentsQuery(
            q, stateEnum, categoryId, departmentId, ownerId,
            confidentialityLevel,
            effectiveDateFrom, effectiveDateTo,
            reviewDueDateFrom, reviewDueDateTo,
            providerEnum,
            Math.Max(1, page),
            Math.Clamp(pageSize, 1, 100),
            sortBy,
            sortDir.Equals("desc", StringComparison.OrdinalIgnoreCase));

        var result = await _mediator.Send(query, ct);
        return Ok(result);
    }

    /// <summary>GET /api/v1/documents/{id} — document detail.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(DocumentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var doc = await _mediator.Send(new GetDocumentByIdQuery(id), ct);
        return doc is null ? NotFound() : Ok(doc);
    }

    /// <summary>PATCH /api/v1/documents/{id} — update metadata.</summary>
    [HttpPatch("{id:guid}")]
    [Authorize(Policy = Policies.CanEditDocument)]
    [ProducesResponseType(typeof(DocumentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateDocumentRequest request, CancellationToken ct)
    {
        try
        {
            var command = new UpdateDocumentCommand(
                id,
                request.Title,
                request.DepartmentId,
                request.ConfidentialityLevel,
                request.EffectiveDate,
                request.ReviewDueDate,
                request.Tags);

            var doc = await _mediator.Send(command, ct);
            return Ok(doc);
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
    }

    /// <summary>DELETE /api/v1/documents/{id} — soft delete.</summary>
    [HttpDelete("{id:guid}")]
    [Authorize(Policy = Policies.CanDeleteDocument)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        try
        {
            await _mediator.Send(new DeleteDocumentCommand(id), ct);
            return NoContent();
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
        catch (ConflictException ex)
        {
            return Conflict(new { error = ex.Message });
        }
    }
}

// ─── Request models ───────────────────────────────────────────────────────────

public record CreateDocumentRequest(
    string? DocumentCode,
    string Title,
    Guid CategoryId,
    Guid? DepartmentId,
    string ConfidentialityLevel,
    DateOnly? EffectiveDate,
    DateOnly? ReviewDueDate,
    int? RetentionMonths,
    string[]? Tags);

public record UpdateDocumentRequest(
    string? Title,
    Guid? DepartmentId,
    string? ConfidentialityLevel,
    DateOnly? EffectiveDate,
    DateOnly? ReviewDueDate,
    string[]? Tags);
