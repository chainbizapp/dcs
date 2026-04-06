using DCS.Application.Common.Behaviours;
using DCS.Application.Documents.DTOs;
using MediatR;

namespace DCS.Application.Documents.Commands.SubmitForReview;

public record SubmitForReviewCommand(
    Guid DocumentId,
    Guid VersionId,
    string? SubmissionNote) : IRequest<WorkflowSubmitResultDto>, IAuditableRequest
{
    public string AuditActionType   => "DOCUMENT_SUBMITTED";
    public string AuditResourceType => "Document";
    public Guid   AuditResourceId   => DocumentId;
    public string? AuditBeforeState => null;
}
