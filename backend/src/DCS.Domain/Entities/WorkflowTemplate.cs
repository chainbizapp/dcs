namespace DCS.Domain.Entities;

public class WorkflowTemplate
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = default!;
    public string? Description { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public Guid CreatedBy { get; private set; }
    public DateTimeOffset? DeletedAt { get; private set; }

    public ICollection<WorkflowStep> Steps { get; private set; } = new List<WorkflowStep>();

    private WorkflowTemplate() { }

    public static WorkflowTemplate Create(string name, string? description, Guid createdBy)
    {
        return new WorkflowTemplate
        {
            Id          = Guid.NewGuid(),
            Name        = name,
            Description = description,
            CreatedBy   = createdBy,
            CreatedAt   = DateTimeOffset.UtcNow,
        };
    }

    public void Update(string name, string? description)
    {
        Name        = name;
        Description = description;
    }

    public void Delete() => DeletedAt = DateTimeOffset.UtcNow;
}
