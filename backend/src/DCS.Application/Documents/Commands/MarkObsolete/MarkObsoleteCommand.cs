using DCS.Application.Common.Behaviours;
using DCS.Application.Documents.DTOs;
using MediatR;

namespace DCS.Application.Documents.Commands.MarkObsolete;

public record MarkObsoleteCommand(
    Guid DocumentId,
    string Reason) : IRequest<MarkObsoleteResultDto>, IAuditableRequest
{
    public string AuditActionType   => "DOCUMENT_MARKED_OBSOLETE";
    public string AuditResourceType => "Document";
    public Guid   AuditResourceId   => DocumentId;
    public string? AuditBeforeState => null;
}
