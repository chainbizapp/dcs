using DCS.Domain.Entities;

namespace DCS.Domain.Interfaces.Repositories;

public interface IWorkflowRepository
{
    Task<WorkflowTemplate?> GetTemplateByIdAsync(Guid id, CancellationToken ct = default);
    Task<WorkflowTemplate?> GetTemplateWithStepsAsync(Guid id, CancellationToken ct = default);
    Task<WorkflowInstance?> GetActiveInstanceForVersionAsync(Guid versionId, CancellationToken ct = default);
    Task<WorkflowInstance?> GetLatestInstanceForVersionAsync(Guid versionId, CancellationToken ct = default);
    Task<WorkflowInstance?> GetInstanceWithStepsAsync(Guid instanceId, CancellationToken ct = default);
    Task<WorkflowStepInstance?> GetActiveStepInstanceAsync(Guid workflowInstanceId, CancellationToken ct = default);
    Task AddInstanceAsync(WorkflowInstance instance, CancellationToken ct = default);
    Task UpdateInstanceAsync(WorkflowInstance instance, CancellationToken ct = default);
    Task AddStepInstanceAsync(WorkflowStepInstance stepInstance, CancellationToken ct = default);
    Task UpdateStepInstanceAsync(WorkflowStepInstance stepInstance, CancellationToken ct = default);
    Task AddApprovalRecordAsync(ApprovalRecord record, CancellationToken ct = default);
    Task<IReadOnlyList<ApprovalRecord>> GetApprovalRecordsForStepAsync(Guid stepInstanceId, CancellationToken ct = default);

    // Admin operations
    Task<List<WorkflowTemplate>> ListTemplatesAsync(CancellationToken ct = default);
    Task AddTemplateAsync(WorkflowTemplate template, CancellationToken ct = default);
    Task AddWorkflowStepAsync(WorkflowStep step, CancellationToken ct = default);
    Task UpdateTemplateAsync(WorkflowTemplate template, CancellationToken ct = default);
    Task RemoveAllStepsAsync(Guid templateId, CancellationToken ct = default);
    Task<bool> HasActiveUsageAsync(Guid templateId, CancellationToken ct = default);
}
