namespace DCS.Domain.Interfaces.Repositories;

/// <summary>
/// Provides optimised queries for the dashboard endpoint.
/// Each method projects directly to the required shape without exposing full domain entities.
/// </summary>
public interface IDashboardRepository
{
    /// <summary>
    /// Returns document versions currently InReview where at least one active workflow step
    /// requires a role held by the caller.
    /// </summary>
    Task<IReadOnlyList<PendingApprovalRow>> GetPendingApprovalsAsync(
        IReadOnlyList<Guid> callerRoleIds,
        CancellationToken   ct = default);

    /// <summary>
    /// Returns Effective documents whose review_due_date falls within [today, today + reminderDays].
    /// Results are filtered to the caller's department (unless crossDept is true).
    /// </summary>
    Task<IReadOnlyList<ReviewDueRow>> GetReviewsDueSoonAsync(
        Guid?     callerDepartmentId,
        bool      crossDept,
        int       reminderDays,
        CancellationToken ct = default);

    /// <summary>
    /// Returns the 5 most recently updated documents the caller has access to.
    /// </summary>
    Task<IReadOnlyList<RecentlyUpdatedRow>> GetRecentlyUpdatedAsync(
        Guid?     callerDepartmentId,
        bool      crossDept,
        CancellationToken ct = default);

    /// <summary>
    /// Returns documents whose retention_expires_at falls within [today, today + daysThreshold].
    /// </summary>
    Task<IReadOnlyList<ExpiringRetentionRow>> GetExpiringRetentionAsync(
        Guid?     callerDepartmentId,
        bool      crossDept,
        int       daysThreshold,
        CancellationToken ct = default);

    /// <summary>
    /// Returns Effective documents whose review_due_date falls within [today, today + reminderDays].
    /// Used by the ReviewReminderJob (no user-scope filtering).
    /// </summary>
    Task<IReadOnlyList<ReviewDueRow>> GetDocumentsDueForReminderAsync(
        int       reminderDays,
        CancellationToken ct = default);
}

public record PendingApprovalRow(
    Guid           DocumentId,
    string         DocumentCode,
    string         Title,
    string         VersionLabel,
    DateTimeOffset SubmittedAt,
    Guid           SubmittedById,
    string         SubmittedByName
);

public record ReviewDueRow(
    Guid     DocumentId,
    string   DocumentCode,
    string   Title,
    DateOnly ReviewDueDate,
    Guid     OwnerId
);

public record RecentlyUpdatedRow(
    Guid           DocumentId,
    string         DocumentCode,
    string         Title,
    string         State,
    DateTimeOffset UpdatedAt
);

public record ExpiringRetentionRow(
    Guid     DocumentId,
    string   DocumentCode,
    string   Title,
    DateOnly RetentionExpiresAt
);
