using DCS.Application.Common.Behaviours;
using DCS.Application.Documents.DTOs;
using MediatR;

namespace DCS.Application.Documents.Commands.ApproveDocument;

public record ApproveDocumentCommand(
    Guid DocumentId,
    Guid VersionId,
    string? Comment) : IRequest<WorkflowActionResultDto>, IAuditableRequest
{
    public string AuditActionType   => "DOCUMENT_APPROVED";
    public string AuditResourceType => "Document";
    public Guid   AuditResourceId   => DocumentId;
    public string? AuditBeforeState => null;
}
