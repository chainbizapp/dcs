namespace DCS.Application.Documents.DTOs;

public record DocumentVersionDto(
    Guid Id,
    Guid DocumentId,
    int VersionMajor,
    int VersionMinor,
    string VersionLabel,
    string State,
    string? ChangeSummary,
    FileReferenceDto? File,
    Guid CreatedById,
    string CreatedByName,
    DateTimeOffset CreatedAt);
