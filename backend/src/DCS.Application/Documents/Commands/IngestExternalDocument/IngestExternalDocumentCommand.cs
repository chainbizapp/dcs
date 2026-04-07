using DCS.Application.Documents.DTOs;
using MediatR;

namespace DCS.Application.Documents.Commands.IngestExternalDocument;

public record IngestExternalDocumentCommand(
    Stream FileContent,
    string FileName,
    string ContentType,
    string Title,
    Guid CategoryId,
    Guid? DepartmentId,
    string? DocumentCode,
    string? ConfidentialityLevel,
    string[] Tags,
    Dictionary<string, string> Metadata,
    int? RetentionMonths) : IRequest<DocumentDto>;
