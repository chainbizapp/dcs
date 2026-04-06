using DCS.Application.Common.Behaviours;
using MediatR;

namespace DCS.Application.Documents.Commands.DeleteDocument;

public record DeleteDocumentCommand(Guid DocumentId) : IRequest, IAuditableRequest
{
    public string AuditActionType   => "DOCUMENT_DELETED";
    public string AuditResourceType => "Document";
    public Guid   AuditResourceId   => DocumentId;
    public string? AuditBeforeState => null;
}
