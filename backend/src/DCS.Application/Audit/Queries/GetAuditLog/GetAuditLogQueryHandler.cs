using DCS.Application.Interfaces;
using DCS.Domain.Interfaces.Repositories;
using MediatR;

namespace DCS.Application.Audit.Queries.GetAuditLog;

public class GetAuditLogQueryHandler : IRequestHandler<GetAuditLogQuery, PaginatedAuditResult>
{
    private readonly IAuditLogRepository _auditLog;
    private readonly ICurrentUserService _currentUser;

    public GetAuditLogQueryHandler(IAuditLogRepository auditLog, ICurrentUserService currentUser)
    {
        _auditLog    = auditLog;
        _currentUser = currentUser;
    }

    public async Task<PaginatedAuditResult> Handle(GetAuditLogQuery request, CancellationToken ct)
    {
        // Only SystemAdministrator and DocumentController may query audit logs.
        // (Controller enforces this via [Authorize(Policy)]; this guard is a belt-and-suspenders check.)
        if (!_currentUser.HasPermission("admin:all") &&
            !_currentUser.HasPermission("audit:view"))
        {
            throw new UnauthorizedAccessException("Insufficient permission to read audit log.");
        }

        var pageSize = Math.Clamp(request.PageSize, 1, 200);
        var page     = Math.Max(1, request.Page);
        var sortDesc = !string.Equals(request.SortDir, "asc", StringComparison.OrdinalIgnoreCase);

        var (items, total) = await _auditLog.QueryAsync(
            request.DocumentId,
            request.ActorId,
            request.ActionType,
            request.ResourceType,
            request.From,
            request.To,
            page,
            pageSize,
            sortDesc,
            ct);

        var dtos = items.Select(a => new AuditLogEntryDto(
            a.Id,
            new AuditActorDto(a.ActorId, a.ActorDisplayName),
            a.ActionType,
            a.ResourceType,
            a.ResourceId,
            a.ResourceName,
            a.BeforeState,
            a.AfterState,
            a.CorrelationId,
            a.IpAddress,
            a.CreatedAt)).ToList();

        return new PaginatedAuditResult(dtos, total, page, pageSize);
    }
}
