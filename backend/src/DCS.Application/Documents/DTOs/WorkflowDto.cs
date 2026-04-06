namespace DCS.Application.Documents.DTOs;

public record WorkflowSubmitResultDto(
    Guid DocumentId,
    Guid VersionId,
    string VersionLabel,
    string NewState,
    Guid WorkflowInstanceId,
    WorkflowCurrentStepDto? CurrentStep);

public record WorkflowCurrentStepDto(
    int StepOrder,
    string StepName,
    string RequiredRole,
    string QuorumType);

public record WorkflowActionResultDto(
    Guid DocumentId,
    Guid VersionId,
    string Action,
    bool StepAdvanced,
    string DocumentState,
    string Message);

public record WorkflowRejectResultDto(
    Guid DocumentId,
    Guid VersionId,
    string Action,
    string DocumentState,
    string Reason);

public record WorkflowSendBackResultDto(
    Guid DocumentId,
    Guid VersionId,
    string Action,
    string DocumentState);

public record MarkEffectiveResultDto(
    Guid DocumentId,
    Guid VersionId,
    string NewState,
    Guid? PreviousVersionObsoleted);

public record MarkObsoleteResultDto(
    Guid DocumentId,
    string NewState);

// ─── GET /workflow response ───────────────────────────────────────────────────

public record WorkflowInstanceDto(
    Guid? WorkflowInstanceId,
    string State,
    DateTimeOffset? StartedAt,
    DateTimeOffset? CompletedAt,
    int? CurrentStepOrder,
    IReadOnlyList<WorkflowStepInstanceDto> Steps);

public record WorkflowStepInstanceDto(
    int StepOrder,
    string StepName,
    string RequiredRole,
    string QuorumType,
    string State,
    IReadOnlyList<ApprovalRecordDto> Approvals);

public record ApprovalRecordDto(
    Guid ActorId,
    string ActorDisplayName,
    string Action,
    string? Comment,
    DateTimeOffset CreatedAt);
