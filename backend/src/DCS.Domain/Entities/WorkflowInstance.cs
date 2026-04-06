using DCS.Domain.Enums;

namespace DCS.Domain.Entities;

public class WorkflowInstance
{
    public Guid Id { get; private set; }
    public Guid VersionId { get; private set; }
    public Guid TemplateId { get; private set; }
    public int? CurrentStepOrder { get; private set; }
    public WorkflowInstanceState State { get; private set; }
    public DateTimeOffset StartedAt { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }

    public DocumentVersion Version { get; private set; } = default!;
    public WorkflowTemplate Template { get; private set; } = default!;
    public ICollection<WorkflowStepInstance> StepInstances { get; private set; } = new List<WorkflowStepInstance>();

    private WorkflowInstance() { }

    public static WorkflowInstance Create(Guid versionId, Guid templateId, int firstStepOrder)
    {
        return new WorkflowInstance
        {
            Id               = Guid.NewGuid(),
            VersionId        = versionId,
            TemplateId       = templateId,
            CurrentStepOrder = firstStepOrder,
            State            = WorkflowInstanceState.Active,
            StartedAt        = DateTimeOffset.UtcNow,
        };
    }

    public void AdvanceToStep(int stepOrder) => CurrentStepOrder = stepOrder;

    public void Complete()
    {
        State       = WorkflowInstanceState.Completed;
        CompletedAt = DateTimeOffset.UtcNow;
    }

    public void Reject()
    {
        State       = WorkflowInstanceState.Rejected;
        CompletedAt = DateTimeOffset.UtcNow;
    }

    public void Recall()
    {
        State       = WorkflowInstanceState.Recalled;
        CompletedAt = DateTimeOffset.UtcNow;
    }
}
