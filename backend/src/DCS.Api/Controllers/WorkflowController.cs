using DCS.Api.Authorization;
using DCS.Application.Documents.Commands.ApproveDocument;
using DCS.Application.Documents.Commands.MarkEffective;
using DCS.Application.Documents.Commands.MarkObsolete;
using DCS.Application.Documents.Commands.RejectDocument;
using DCS.Application.Documents.Commands.SendBackForRevision;
using DCS.Application.Documents.Commands.SubmitForReview;
using DCS.Application.Documents.DTOs;
using DCS.Application.Documents.Queries.GetWorkflow;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DCS.Api.Controllers;

[ApiController]
[Route("api/v1/documents/{documentId:guid}")]
[Authorize]
[Produces("application/json")]
public class WorkflowController : ControllerBase
{
    private readonly IMediator _mediator;

    public WorkflowController(IMediator mediator) => _mediator = mediator;

    /// <summary>POST /api/v1/documents/{id}/versions/{versionId}/submit</summary>
    [HttpPost("versions/{versionId:guid}/submit")]
    [Authorize(Policy = Policies.CanSubmitForReview)]
    [ProducesResponseType(typeof(WorkflowSubmitResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Submit(
        Guid documentId,
        Guid versionId,
        [FromBody] SubmitForReviewRequest body,
        CancellationToken ct)
    {
        var result = await _mediator.Send(
            new SubmitForReviewCommand(documentId, versionId, body.SubmissionNote), ct);
        return Ok(result);
    }

    /// <summary>POST /api/v1/documents/{id}/versions/{versionId}/approve</summary>
    [HttpPost("versions/{versionId:guid}/approve")]
    [Authorize(Policy = Policies.CanApprove)]
    [ProducesResponseType(typeof(WorkflowActionResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Approve(
        Guid documentId,
        Guid versionId,
        [FromBody] ApproveRequest body,
        CancellationToken ct)
    {
        var result = await _mediator.Send(
            new ApproveDocumentCommand(documentId, versionId, body.Comment), ct);
        return Ok(result);
    }

    /// <summary>POST /api/v1/documents/{id}/versions/{versionId}/reject</summary>
    [HttpPost("versions/{versionId:guid}/reject")]
    [Authorize(Policy = Policies.CanApprove)]
    [ProducesResponseType(typeof(WorkflowRejectResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Reject(
        Guid documentId,
        Guid versionId,
        [FromBody] RejectRequest body,
        CancellationToken ct)
    {
        var result = await _mediator.Send(
            new RejectDocumentCommand(documentId, versionId, body.Reason), ct);
        return Ok(result);
    }

    /// <summary>POST /api/v1/documents/{id}/versions/{versionId}/send-back</summary>
    [HttpPost("versions/{versionId:guid}/send-back")]
    [Authorize(Policy = Policies.CanReview)]
    [ProducesResponseType(typeof(WorkflowSendBackResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SendBack(
        Guid documentId,
        Guid versionId,
        [FromBody] SendBackRequest body,
        CancellationToken ct)
    {
        var result = await _mediator.Send(
            new SendBackForRevisionCommand(documentId, versionId, body.Comment), ct);
        return Ok(result);
    }

    /// <summary>POST /api/v1/documents/{id}/mark-effective</summary>
    [HttpPost("mark-effective")]
    [Authorize(Policy = Policies.CanMarkEffective)]
    [ProducesResponseType(typeof(MarkEffectiveResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> MarkEffective(
        Guid documentId,
        [FromBody] MarkEffectiveRequest body,
        CancellationToken ct)
    {
        var result = await _mediator.Send(
            new MarkEffectiveCommand(documentId, body.VersionId, body.Note), ct);
        return Ok(result);
    }

    /// <summary>POST /api/v1/documents/{id}/mark-obsolete</summary>
    [HttpPost("mark-obsolete")]
    [Authorize(Policy = Policies.CanMarkObsolete)]
    [ProducesResponseType(typeof(MarkObsoleteResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> MarkObsolete(
        Guid documentId,
        [FromBody] MarkObsoleteRequest body,
        CancellationToken ct)
    {
        var result = await _mediator.Send(
            new MarkObsoleteCommand(documentId, body.Reason), ct);
        return Ok(result);
    }

    /// <summary>GET /api/v1/documents/{id}/versions/{versionId}/workflow</summary>
    [HttpGet("versions/{versionId:guid}/workflow")]
    [ProducesResponseType(typeof(WorkflowInstanceDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetWorkflow(
        Guid documentId,
        Guid versionId,
        CancellationToken ct)
    {
        var result = await _mediator.Send(new GetWorkflowQuery(documentId, versionId), ct);
        return Ok(result);
    }
}

// ─── Request bodies ───────────────────────────────────────────────────────────

public record SubmitForReviewRequest(string? SubmissionNote);
public record ApproveRequest(string? Comment);
public record RejectRequest(string Reason);
public record SendBackRequest(string? Comment);
public record MarkEffectiveRequest(Guid VersionId, string? Note = null);
public record MarkObsoleteRequest(string Reason);
