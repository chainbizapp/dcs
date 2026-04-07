using DCS.Application.Common.Behaviours;
using DCS.Application.Documents.DTOs;
using MediatR;

namespace DCS.Application.Documents.Commands.UploadVersion;

public record UploadVersionCommand(
    Guid DocumentId,
    Stream FileContent,
    string FileName,
    string ContentType,
    string? VersionType,   // "major" or "minor"
    string? ChangeSummary,
    Stream? PdfFileContent = null,
    string? PdfFileName = null,
    string? PdfContentType = null) : IRequest<DocumentVersionDto>, IAuditableRequest
{
    public string AuditActionType   => "VERSION_UPLOADED";
    public string AuditResourceType => "Document";
    public Guid   AuditResourceId   => DocumentId;
    public string? AuditBeforeState => null;
}
