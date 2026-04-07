using DCS.Application.Common;
using MediatR;

namespace DCS.Application.Audit.Queries.GetAuditLog;

public record AuditLogEntryDto(
    Guid Id,
    AuditActorDto Actor,
    string ActionType,
    string ResourceType,
    Guid ResourceId,
    string? ResourceName,
    string? BeforeState,
    string? AfterState,
    string CorrelationId,
    string? IpAddress,
    DateTimeOffset CreatedAt);

public record AuditActorDto(Guid? Id, string DisplayName);

public record GetAuditLogQuery(
    Guid? DocumentId,
    Guid? ActorId,
    string? ActionType,
    string? ResourceType,
    DateTimeOffset? From,
    DateTimeOffset? To,
    int Page,
    int PageSize,
    string SortDir = "desc") : IRequest<PaginatedAuditResult>;

public record PaginatedAuditResult(
    IReadOnlyList<AuditLogEntryDto> Items,
    int TotalCount,
    int Page,
    int PageSize);
