using DCS.Application.Common.Behaviours;
using DCS.Application.Documents.DTOs;
using MediatR;

namespace DCS.Application.Documents.Commands.MarkEffective;

public record MarkEffectiveCommand(
    Guid DocumentId,
    Guid VersionId,
    string? Note) : IRequest<MarkEffectiveResultDto>, IAuditableRequest
{
    public string AuditActionType   => "DOCUMENT_MARKED_EFFECTIVE";
    public string AuditResourceType => "Document";
    public Guid   AuditResourceId   => DocumentId;
    public string? AuditBeforeState => null;
}
