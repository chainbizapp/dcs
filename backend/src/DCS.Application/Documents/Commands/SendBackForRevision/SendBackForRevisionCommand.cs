using DCS.Application.Common.Behaviours;
using DCS.Application.Documents.DTOs;
using MediatR;

namespace DCS.Application.Documents.Commands.SendBackForRevision;

public record SendBackForRevisionCommand(
    Guid DocumentId,
    Guid VersionId,
    string? Comment) : IRequest<WorkflowSendBackResultDto>, IAuditableRequest
{
    public string AuditActionType   => "DOCUMENT_SENT_BACK";
    public string AuditResourceType => "Document";
    public Guid   AuditResourceId   => DocumentId;
    public string? AuditBeforeState => null;
}
