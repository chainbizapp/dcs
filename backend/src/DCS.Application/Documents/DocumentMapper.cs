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
        var file = v.FileReferences?.FirstOrDefault();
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
            file is not null ? ToFileDto(file) : null);
    }

    public static DocumentVersionDto ToVersionDto(DocumentVersion v, string createdByName)
    {
        var file = v.FileReferences?.FirstOrDefault();
        return new DocumentVersionDto(
            v.Id,
            v.DocumentId,
            v.VersionMajor,
            v.VersionMinor,
            v.VersionLabel,
            v.State.ToString().ToLowerInvariant(),
            v.ChangeSummary,
            file is not null ? ToFileDto(file) : null,
            v.CreatedBy,
            createdByName,
            v.CreatedAt);
    }

    public static FileReferenceDto ToFileDto(FileReference f) => new(
        f.Id,
        f.FileName,
        f.FileSizeBytes,
        f.MimeType,
        f.StorageProvider.ToString().ToLowerInvariant(),
        f.UploadedAt);
}
