namespace DCS.Application.Documents.DTOs;

public record DocumentVersionDto(
    Guid Id,
    Guid DocumentId,
    string DocumentCode,
    string Title,
    int VersionMajor,
    int VersionMinor,
    string VersionLabel,
    string State,
    string? ChangeSummary,
    /// <summary>PDF review copy. Null until submitted for review.</summary>
    DCS.Application.Documents.DTOs.FileReferenceDto? File,
    /// <summary>Original source file (.docx).</summary>
    DCS.Application.Documents.DTOs.FileReferenceDto? SourceFile,
    Guid CreatedById,
    string CreatedByName,
    DateTimeOffset CreatedAt) : DCS.Application.Common.Behaviours.IAuditableResult
{
    Guid DCS.Application.Common.Behaviours.IAuditableResult.AuditResourceId => DocumentId;
    string? DCS.Application.Common.Behaviours.IAuditableResult.AuditResourceName => $"{DocumentCode} - {Title}";
}
