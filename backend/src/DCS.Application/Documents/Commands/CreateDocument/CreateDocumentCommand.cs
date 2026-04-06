using DCS.Application.Common.Behaviours;
using DCS.Application.Documents.DTOs;
using MediatR;

namespace DCS.Application.Documents.Commands.CreateDocument;

public record CreateDocumentCommand(
    string? DocumentCode,
    string Title,
    Guid CategoryId,
    Guid? DepartmentId,
    string ConfidentialityLevel,
    DateOnly? EffectiveDate,
    DateOnly? ReviewDueDate,
    int? RetentionMonths,
    string[] Tags) : IRequest<DocumentDto>, IAuditableRequest
{
    public string AuditActionType   => "DOCUMENT_CREATED";
    public string AuditResourceType => "Document";
    public Guid   AuditResourceId   => Guid.Empty; // overwritten after creation
    public string? AuditBeforeState => null;
}
