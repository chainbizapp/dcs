using DCS.Application.Common.Behaviours;
using DCS.Application.Documents.DTOs;
using MediatR;

namespace DCS.Application.Documents.Commands.UpdateDocument;

public record UpdateDocumentCommand(
    Guid DocumentId,
    string? Title,
    Guid? DepartmentId,
    string? ConfidentialityLevel,
    DateOnly? EffectiveDate,
    DateOnly? ReviewDueDate,
    string[]? Tags) : IRequest<DocumentDto>, IAuditableRequest
{
    public string AuditActionType   => "DOCUMENT_METADATA_UPDATED";
    public string AuditResourceType => "Document";
    public Guid   AuditResourceId   => DocumentId;
    public string? AuditBeforeState => null;
}
