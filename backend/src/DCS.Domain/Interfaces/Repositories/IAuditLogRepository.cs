using DCS.Domain.Entities;

namespace DCS.Domain.Interfaces.Repositories;

public interface IAuditLogRepository
{
    Task AddAsync(AuditLogEntry entry, CancellationToken ct = default);
    Task<(IReadOnlyList<AuditLogEntry> Items, int TotalCount)> QueryAsync(
        Guid? documentId,
        Guid? actorId,
        string? actionType,
        string? resourceType,
        DateTimeOffset? from,
        DateTimeOffset? to,
        int page,
        int pageSize,
        bool sortDesc = true,
        CancellationToken ct = default);
    Task<IReadOnlyList<AuditLogEntry>> QueryForExportAsync(
        Guid? documentId,
        Guid? actorId,
        string? actionType,
        string? resourceType,
        DateTimeOffset? from,
        DateTimeOffset? to,
        CancellationToken ct = default);
    // No Update or Delete methods — audit log is immutable.
}
