using DCS.Domain.Enums;
using DCS.Domain.Exceptions;

namespace DCS.Domain.Entities;

public class ApprovalRecord
{
    public Guid Id { get; private set; }
    public Guid StepInstanceId { get; private set; }
    public Guid ActorId { get; private set; }
    public ApprovalAction Action { get; private set; }
    public string? Comment { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public WorkflowStepInstance StepInstance { get; private set; } = default!;
    public User Actor { get; private set; } = default!;

    private ApprovalRecord() { }

    public static ApprovalRecord Create(Guid stepInstanceId, Guid actorId, ApprovalAction action, string? comment)
    {
        if (action == ApprovalAction.Reject && string.IsNullOrWhiteSpace(comment))
            throw new DomainException("A rejection reason is required.");

        return new ApprovalRecord
        {
            Id              = Guid.NewGuid(),
            StepInstanceId  = stepInstanceId,
            ActorId         = actorId,
            Action          = action,
            Comment         = comment,
            CreatedAt       = DateTimeOffset.UtcNow,
        };
    }
}
