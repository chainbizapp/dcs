namespace DCS.Application.Documents.DTOs;

public record DashboardDto(
    DashboardSection<PendingApprovalItemDto>  PendingApprovals,
    DashboardSection<ReviewDueItemDto>        ReviewsDueSoon,
    DashboardSection<RecentlyUpdatedItemDto>  RecentlyUpdated,
    DashboardSection<ExpiringRetentionItemDto> ExpiringRetention
);

public record DashboardSection<T>(int Count, IReadOnlyList<T> Items);

public record PendingApprovalItemDto(
    Guid            DocumentId,
    string          DocumentCode,
    string          Title,
    string          VersionLabel,
    DateTimeOffset  SubmittedAt,
    ActorSummaryDto SubmittedBy
);

public record ReviewDueItemDto(
    Guid    DocumentId,
    string  DocumentCode,
    string  Title,
    DateOnly ReviewDueDate
);

public record RecentlyUpdatedItemDto(
    Guid           DocumentId,
    string         DocumentCode,
    string         Title,
    string         State,
    DateTimeOffset UpdatedAt
);

public record ExpiringRetentionItemDto(
    Guid     DocumentId,
    string   DocumentCode,
    string   Title,
    DateOnly RetentionExpiresAt
);

public record ActorSummaryDto(Guid Id, string DisplayName);
