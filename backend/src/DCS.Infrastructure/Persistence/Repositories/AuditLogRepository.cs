using DCS.Domain.Entities;
using DCS.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace DCS.Infrastructure.Persistence.Repositories;

public class AuditLogRepository : IAuditLogRepository
{
    private readonly DcsDbContext _db;

    public AuditLogRepository(DcsDbContext db) => _db = db;

    public async Task AddAsync(AuditLogEntry entry, CancellationToken ct = default)
    {
        await _db.AuditLogEntries.AddAsync(entry, ct);
    }

    public async Task<(IReadOnlyList<AuditLogEntry> Items, int TotalCount)> QueryAsync(
        Guid? documentId,
        Guid? actorId,
        string? actionType,
        string? resourceType,
        DateTimeOffset? from,
        DateTimeOffset? to,
        int page,
        int pageSize,
        bool sortDesc = true,
        CancellationToken ct = default)
    {
        var q = BuildQuery(documentId, actorId, actionType, resourceType, from, to);
        var total = await q.CountAsync(ct);

        q = sortDesc ? q.OrderByDescending(a => a.CreatedAt) : q.OrderBy(a => a.CreatedAt);

        var items = await q.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return (items, total);
    }

    public async Task<IReadOnlyList<AuditLogEntry>> QueryForExportAsync(
        Guid? documentId,
        Guid? actorId,
        string? actionType,
        string? resourceType,
        DateTimeOffset? from,
        DateTimeOffset? to,
        CancellationToken ct = default)
    {
        return await BuildQuery(documentId, actorId, actionType, resourceType, from, to)
                    .OrderBy(a => a.CreatedAt)
                    .ToListAsync(ct);
    }

    private IQueryable<AuditLogEntry> BuildQuery(
        Guid? documentId,
        Guid? actorId,
        string? actionType,
        string? resourceType,
        DateTimeOffset? from,
        DateTimeOffset? to)
    {
        var q = _db.AuditLogEntries.AsQueryable();

        if (documentId.HasValue)
            q = q.Where(a => a.ResourceId == documentId.Value);

        if (actorId.HasValue)
            q = q.Where(a => a.ActorId == actorId.Value);

        if (!string.IsNullOrWhiteSpace(actionType))
            q = q.Where(a => a.ActionType == actionType);

        if (!string.IsNullOrWhiteSpace(resourceType))
            q = q.Where(a => a.ResourceType == resourceType);

        if (from.HasValue)
            q = q.Where(a => a.CreatedAt >= from.Value);

        if (to.HasValue)
            q = q.Where(a => a.CreatedAt <= to.Value);

        return q;
    }
}
