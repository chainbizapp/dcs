using MediatR;

namespace DCS.Application.Audit.Queries.ExportAuditLog;

public record ExportAuditLogQuery(
    Guid? DocumentId,
    Guid? ActorId,
    string? ActionType,
    string? ResourceType,
    DateTimeOffset? From,
    DateTimeOffset? To) : IRequest<ExportAuditLogResult>;

public record ExportAuditLogResult(Stream CsvStream, string FileName);
