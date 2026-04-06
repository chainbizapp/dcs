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
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt) : IAuditableResult
{
    Guid IAuditableResult.AuditResourceId => Id;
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
    FileReferenceDto? File);

public record FileReferenceDto(
    Guid Id,
    string FileName,
    long FileSizeBytes,
    string MimeType,
    string StorageProvider,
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
