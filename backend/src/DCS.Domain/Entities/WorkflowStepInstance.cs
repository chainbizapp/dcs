using DCS.Domain.Enums;

namespace DCS.Domain.Entities;

public class WorkflowStepInstance
{
    public Guid Id { get; private set; }
    public Guid WorkflowInstanceId { get; private set; }
    public Guid StepId { get; private set; }
    public int StepOrder { get; private set; }
    public WorkflowStepInstanceState State { get; private set; }
    public DateTimeOffset? StartedAt { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }

    public WorkflowInstance WorkflowInstance { get; private set; } = default!;
    public WorkflowStep Step { get; private set; } = default!;
    public ICollection<ApprovalRecord> ApprovalRecords { get; private set; } = new List<ApprovalRecord>();

    private WorkflowStepInstance() { }

    public static WorkflowStepInstance Create(Guid workflowInstanceId, Guid stepId, int stepOrder, bool isActive = false)
    {
        return new WorkflowStepInstance
        {
            Id                 = Guid.NewGuid(),
            WorkflowInstanceId = workflowInstanceId,
            StepId             = stepId,
            StepOrder          = stepOrder,
            State              = isActive ? WorkflowStepInstanceState.Active : WorkflowStepInstanceState.Pending,
            StartedAt          = isActive ? DateTimeOffset.UtcNow : null,
        };
    }

    public void Activate()
    {
        State     = WorkflowStepInstanceState.Active;
        StartedAt = DateTimeOffset.UtcNow;
    }

    public void Complete()
    {
        State       = WorkflowStepInstanceState.Completed;
        CompletedAt = DateTimeOffset.UtcNow;
    }

    public void Reject()
    {
        State       = WorkflowStepInstanceState.Rejected;
        CompletedAt = DateTimeOffset.UtcNow;
    }
}
