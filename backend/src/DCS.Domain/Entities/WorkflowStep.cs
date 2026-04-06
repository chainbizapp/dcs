using DCS.Domain.Enums;

namespace DCS.Domain.Entities;

public class WorkflowStep
{
    public Guid Id { get; private set; }
    public Guid TemplateId { get; private set; }
    public int StepOrder { get; private set; }
    public string Name { get; private set; } = default!;
    public Guid RequiredRoleId { get; private set; }
    public QuorumType QuorumType { get; private set; }

    public WorkflowTemplate Template { get; private set; } = default!;
    public Role RequiredRole { get; private set; } = default!;

    private WorkflowStep() { }

    public static WorkflowStep Create(Guid templateId, int stepOrder, string name, Guid requiredRoleId, QuorumType quorumType = QuorumType.Unanimous)
    {
        return new WorkflowStep
        {
            Id             = Guid.NewGuid(),
            TemplateId     = templateId,
            StepOrder      = stepOrder,
            Name           = name,
            RequiredRoleId = requiredRoleId,
            QuorumType     = quorumType,
        };
    }
}
