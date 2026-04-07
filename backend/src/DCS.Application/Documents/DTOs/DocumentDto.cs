using DCS.Application.Common;

namespace DCS.Application.Documents.DTOs;

public record DocumentDto(
    Guid Id,
    string DocumentCode,
    string Title,
    string State,
    string? VersionLabel,
    Guid CategoryId,
    string CategoryName,
    Guid? DepartmentId,
    string? DepartmentName,
    Guid OwnerId,
    string OwnerDisplayName,
    string ConfidentialityLevel,
    string[] Tags,
    DateOnly? EffectiveDate,
    DateOnly? ReviewDueDate,
    DateOnly? RetentionExpiresAt,
    DocumentVersionDetailDto? ActiveVersion,
    Dictionary<string, string> Metadata,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt) : DCS.Application.Common.Behaviours.IAuditableResult
{
    Guid DCS.Application.Common.Behaviours.IAuditableResult.AuditResourceId => Id;
    string? DCS.Application.Common.Behaviours.IAuditableResult.AuditResourceName => $"{DocumentCode} - {Title}";
}

public record DocumentVersionDetailDto(
    Guid Id,
    int VersionMajor,
    int VersionMinor,
    string VersionLabel,
    string State,
    string? ChangeSummary,
    Guid CreatedById,
    string CreatedByName,
    DateTimeOffset CreatedAt,
    /// <summary>The PDF review copy — what approvers see. Null until submitted for review.</summary>
    FileReferenceDto? File,
    /// <summary>The original source file (.docx). Only shown to document owner and admins.</summary>
    FileReferenceDto? SourceFile);

public record FileReferenceDto(
    Guid Id,
    string FileName,
    string ObjectKey,
    long FileSizeBytes,
    string MimeType,
    string StorageProvider,
    string Role,
    DateTimeOffset UploadedAt);

public record DocumentSummaryDto(
    Guid Id,
    string DocumentCode,
    string Title,
    string State,
    string? VersionLabel,
    string CategoryName,
    string? DepartmentName,
    Guid OwnerId,
    string OwnerDisplayName,
    string ConfidentialityLevel,
    DateOnly? ReviewDueDate,
    DateTimeOffset UpdatedAt);
