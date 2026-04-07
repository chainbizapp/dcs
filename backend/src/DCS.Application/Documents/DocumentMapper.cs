using DCS.Domain.Entities;
using DCS.Application.Documents.DTOs;

namespace DCS.Application.Documents;

public static class DocumentMapper
{
    public static DocumentDto ToDto(Document d)
    {
        var activeVer = d.ActiveVersion is not null ? ToVersionDetailDto(d.ActiveVersion) : null;
        var versionLabel = d.ActiveVersion?.VersionLabel;

        return new DocumentDto(
            d.Id,
            d.DocumentCode,
            d.Title,
            d.State.ToString().ToLowerInvariant(),
            versionLabel,
            d.CategoryId,
            d.Category?.Name ?? string.Empty,
            d.DepartmentId,
            d.Department?.Name,
            d.OwnerId,
            d.Owner?.DisplayName ?? string.Empty,
            d.ConfidentialityLevel,
            d.Tags,
            d.EffectiveDate,
            d.ReviewDueDate,
            d.RetentionExpiresAt,
            activeVer,
            d.Metadata ?? new Dictionary<string, string>(),
            d.CreatedAt,
            d.UpdatedAt);
    }

    public static DocumentSummaryDto ToSummaryDto(Document d)
    {
        var versionLabel = d.ActiveVersion?.VersionLabel;

        return new DocumentSummaryDto(
            d.Id,
            d.DocumentCode,
            d.Title,
            d.State.ToString().ToLowerInvariant(),
            versionLabel,
            d.Category?.Name ?? string.Empty,
            d.Department?.Name,
            d.OwnerId,
            d.Owner?.DisplayName ?? string.Empty,
            d.ConfidentialityLevel,
            d.ReviewDueDate,
            d.UpdatedAt);
    }

    public static DocumentVersionDetailDto ToVersionDetailDto(DocumentVersion v)
    {
        var reviewCopy = v.FileReferences?.FirstOrDefault(f => f.Role == DCS.Domain.Enums.FileRole.ReviewCopy);
        var source     = v.FileReferences?.FirstOrDefault(f => f.Role == DCS.Domain.Enums.FileRole.Source);
        return new DocumentVersionDetailDto(
            v.Id,
            v.VersionMajor,
            v.VersionMinor,
            v.VersionLabel,
            v.State.ToString().ToLowerInvariant(),
            v.ChangeSummary,
            v.CreatedBy,
            string.Empty, // hydrated by query handler
            v.CreatedAt,
            reviewCopy is not null ? ToFileDto(reviewCopy) : null,
            source     is not null ? ToFileDto(source)     : null);
    }

    public static DocumentVersionDto ToVersionDto(DocumentVersion v, string createdByName, string documentCode, string title)
    {
        var reviewCopy = v.FileReferences?.FirstOrDefault(f => f.Role == DCS.Domain.Enums.FileRole.ReviewCopy);
        var source     = v.FileReferences?.FirstOrDefault(f => f.Role == DCS.Domain.Enums.FileRole.Source);
        return new DocumentVersionDto(
            v.Id,
            v.DocumentId,
            documentCode,
            title,
            v.VersionMajor,
            v.VersionMinor,
            v.VersionLabel,
            v.State.ToString().ToLowerInvariant(),
            v.ChangeSummary,
            reviewCopy is not null ? ToFileDto(reviewCopy) : null,
            source     is not null ? ToFileDto(source)     : null,
            v.CreatedBy,
            createdByName,
            v.CreatedAt);
    }

    public static FileReferenceDto ToFileDto(FileReference f) => new(
        f.Id,
        f.FileName,
        f.ObjectKey,
        f.FileSizeBytes,
        f.MimeType,
        f.StorageProvider.ToString().ToLowerInvariant(),
        f.Role.ToString().ToLowerInvariant(),
        f.UploadedAt);
}
