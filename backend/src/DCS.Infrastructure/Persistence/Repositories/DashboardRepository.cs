using DCS.Domain.Enums;
using DCS.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace DCS.Infrastructure.Persistence.Repositories;

public class DashboardRepository : IDashboardRepository
{
    private readonly DcsDbContext _db;

    public DashboardRepository(DcsDbContext db) => _db = db;

    public async Task<IReadOnlyList<PendingApprovalRow>> GetPendingApprovalsAsync(
        IReadOnlyList<Guid> callerRoleIds,
        CancellationToken   ct = default)
    {
        // Document versions currently InReview where the active workflow step
        // requires a role the caller holds.
        var rows = await (
            from dv  in _db.DocumentVersions
            join d   in _db.Documents         on dv.DocumentId          equals d.Id
            join wi  in _db.WorkflowInstances  on dv.Id                  equals wi.VersionId
            join wsi in _db.WorkflowStepInstances on wi.Id               equals wsi.WorkflowInstanceId
            join ws  in _db.WorkflowSteps      on wsi.StepId             equals ws.Id
            join owner in _db.Users            on d.OwnerId              equals owner.Id
            where dv.State == DocumentState.InReview
               && wi.State == WorkflowInstanceState.Active
               && wsi.State == WorkflowStepInstanceState.Active
               && callerRoleIds.Contains(ws.RequiredRoleId)
            orderby wi.StartedAt descending
            select new PendingApprovalRow(
                d.Id,
                d.DocumentCode,
                d.Title,
                dv.VersionMajor + "." + dv.VersionMinor,
                wi.StartedAt,
                owner.Id,
                owner.DisplayName
            )
        ).Take(20).ToListAsync(ct);

        return rows;
    }

    public async Task<IReadOnlyList<ReviewDueRow>> GetReviewsDueSoonAsync(
        Guid?     callerDepartmentId,
        bool      crossDept,
        int       reminderDays,
        CancellationToken ct = default)
    {
        var today  = DateOnly.FromDateTime(DateTime.UtcNow.Date);
        var cutoff = today.AddDays(reminderDays);

        var q = _db.Documents
            .Where(d => d.State == DocumentState.Effective
                     && d.ReviewDueDate.HasValue
                     && d.ReviewDueDate.Value >= today
                     && d.ReviewDueDate.Value <= cutoff);

        if (!crossDept && callerDepartmentId.HasValue)
            q = q.Where(d => d.DepartmentId == null || d.DepartmentId == callerDepartmentId.Value);

        var rows = await q
            .OrderBy(d => d.ReviewDueDate)
            .Take(20)
            .Select(d => new ReviewDueRow(d.Id, d.DocumentCode, d.Title, d.ReviewDueDate!.Value, d.OwnerId))
            .ToListAsync(ct);

        return rows;
    }

    public async Task<IReadOnlyList<RecentlyUpdatedRow>> GetRecentlyUpdatedAsync(
        Guid?     callerDepartmentId,
        bool      crossDept,
        CancellationToken ct = default)
    {
        var q = _db.Documents.AsQueryable();

        if (!crossDept && callerDepartmentId.HasValue)
            q = q.Where(d => d.DepartmentId == null || d.DepartmentId == callerDepartmentId.Value);

        var rows = await q
            .OrderByDescending(d => d.UpdatedAt)
            .Take(5)
            .Select(d => new RecentlyUpdatedRow(d.Id, d.DocumentCode, d.Title, d.State.ToString(), d.UpdatedAt))
            .ToListAsync(ct);

        return rows;
    }

    public async Task<IReadOnlyList<ExpiringRetentionRow>> GetExpiringRetentionAsync(
        Guid?     callerDepartmentId,
        bool      crossDept,
        int       daysThreshold,
        CancellationToken ct = default)
    {
        var today  = DateOnly.FromDateTime(DateTime.UtcNow.Date);
        var cutoff = today.AddDays(daysThreshold);

        var q = _db.Documents
            .Where(d => d.RetentionExpiresAt.HasValue
                     && d.RetentionExpiresAt.Value >= today
                     && d.RetentionExpiresAt.Value <= cutoff);

        if (!crossDept && callerDepartmentId.HasValue)
            q = q.Where(d => d.DepartmentId == null || d.DepartmentId == callerDepartmentId.Value);

        var rows = await q
            .OrderBy(d => d.RetentionExpiresAt)
            .Take(20)
            .Select(d => new ExpiringRetentionRow(d.Id, d.DocumentCode, d.Title, d.RetentionExpiresAt!.Value))
            .ToListAsync(ct);

        return rows;
    }

    public async Task<IReadOnlyList<ReviewDueRow>> GetDocumentsDueForReminderAsync(
        int       reminderDays,
        CancellationToken ct = default)
    {
        var today  = DateOnly.FromDateTime(DateTime.UtcNow.Date);
        var cutoff = today.AddDays(reminderDays);

        var rows = await _db.Documents
            .Where(d => d.State == DocumentState.Effective
                     && d.ReviewDueDate.HasValue
                     && d.ReviewDueDate.Value >= today
                     && d.ReviewDueDate.Value <= cutoff)
            .Select(d => new ReviewDueRow(d.Id, d.DocumentCode, d.Title, d.ReviewDueDate!.Value, d.OwnerId))
            .ToListAsync(ct);

        return rows;
    }
}
