using DCS.Application.Documents.DTOs;
using DCS.Application.Interfaces;
using DCS.Domain.Interfaces.Repositories;
using MediatR;

namespace DCS.Application.Documents.Queries.GetDashboard;

public class GetDashboardQueryHandler : IRequestHandler<GetDashboardQuery, DashboardDto>
{
    private readonly IDashboardRepository _dashboard;
    private readonly IUserRepository      _users;
    private readonly ICurrentUserService  _currentUser;

    public GetDashboardQueryHandler(
        IDashboardRepository dashboard,
        IUserRepository      users,
        ICurrentUserService  currentUser)
    {
        _dashboard   = dashboard;
        _users       = users;
        _currentUser = currentUser;
    }

    public async Task<DashboardDto> Handle(GetDashboardQuery request, CancellationToken ct)
    {
        var userId = _currentUser.UserId;

        // Load the caller's full user record (includes roles)
        var caller = await _users.GetByIdAsync(userId, ct);

        var callerRoleIds   = caller?.UserRoles.Select(ur => ur.RoleId).ToList()
                              ?? new List<Guid>();
        var callerDeptId    = caller?.DepartmentId;
        var permissions     = await _users.GetUserPermissionsAsync(userId, ct);
        var hasCrossDept    = permissions.Contains("admin:all") || permissions.Contains("cross_department");

        // Default reminder window; actual value is stored in system_settings
        // and read by the ReviewReminderJob at execution time.
        const int reminderDays = 14;

        // --- Pending Approvals (only for users with approver/reviewer roles) ---
        var pendingRows = callerRoleIds.Count > 0
            ? await _dashboard.GetPendingApprovalsAsync(callerRoleIds, ct)
            : [];

        var pendingItems = pendingRows.Select(r => new PendingApprovalItemDto(
            r.DocumentId,
            r.DocumentCode,
            r.Title,
            r.VersionLabel,
            r.SubmittedAt,
            new ActorSummaryDto(r.SubmittedById, r.SubmittedByName)
        )).ToList();

        // --- Reviews Due Soon ---
        var reviewDueRows = await _dashboard.GetReviewsDueSoonAsync(callerDeptId, hasCrossDept, reminderDays, ct);
        var reviewDueItems = reviewDueRows.Select(r => new ReviewDueItemDto(
            r.DocumentId, r.DocumentCode, r.Title, r.ReviewDueDate
        )).ToList();

        // --- Recently Updated ---
        var recentRows = await _dashboard.GetRecentlyUpdatedAsync(callerDeptId, hasCrossDept, ct);
        var recentItems = recentRows.Select(r => new RecentlyUpdatedItemDto(
            r.DocumentId, r.DocumentCode, r.Title, r.State, r.UpdatedAt
        )).ToList();

        // --- Expiring Retention (within 90 days) ---
        var expiringRows = await _dashboard.GetExpiringRetentionAsync(callerDeptId, hasCrossDept, 90, ct);
        var expiringItems = expiringRows.Select(r => new ExpiringRetentionItemDto(
            r.DocumentId, r.DocumentCode, r.Title, r.RetentionExpiresAt
        )).ToList();

        return new DashboardDto(
            new DashboardSection<PendingApprovalItemDto>(pendingItems.Count, pendingItems),
            new DashboardSection<ReviewDueItemDto>(reviewDueItems.Count, reviewDueItems),
            new DashboardSection<RecentlyUpdatedItemDto>(recentItems.Count, recentItems),
            new DashboardSection<ExpiringRetentionItemDto>(expiringItems.Count, expiringItems)
        );
    }
}
