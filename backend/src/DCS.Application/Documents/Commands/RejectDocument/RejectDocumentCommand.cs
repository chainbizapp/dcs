using DCS.Application.Common.Behaviours;
using DCS.Application.Documents.DTOs;
using MediatR;

namespace DCS.Application.Documents.Commands.RejectDocument;

public record RejectDocumentCommand(
    Guid DocumentId,
    Guid VersionId,
    string Reason) : IRequest<WorkflowRejectResultDto>, IAuditableRequest
{
    public string AuditActionType   => "DOCUMENT_REJECTED";
    public string AuditResourceType => "Document";
    public Guid   AuditResourceId   => DocumentId;
    public string? AuditBeforeState => null;
}
