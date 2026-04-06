namespace DCS.Domain.Entities;

public class DocumentCategory
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = default!;
    public string Code { get; private set; } = default!;
    public string? Description { get; private set; }
    public Guid? WorkflowTemplateId { get; private set; }
    public int? RetentionMonths { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public Guid CreatedBy { get; private set; }
    public DateTimeOffset? DeletedAt { get; private set; }
    public Guid? DeletedBy { get; private set; }

    public WorkflowTemplate? WorkflowTemplate { get; private set; }

    private DocumentCategory() { }

    public static DocumentCategory Create(string name, string code, string? description, Guid? workflowTemplateId, int? retentionMonths, Guid createdBy)
    {
        return new DocumentCategory
        {
            Id                 = Guid.NewGuid(),
            Name               = name,
            Code               = code.ToUpperInvariant(),
            Description        = description,
            WorkflowTemplateId = workflowTemplateId,
            RetentionMonths    = retentionMonths,
            CreatedBy          = createdBy,
            CreatedAt          = DateTimeOffset.UtcNow,
        };
    }

    public void Update(string name, string code, string? description, Guid? workflowTemplateId, int? retentionMonths)
    {
        Name               = name;
        Code               = code.ToUpperInvariant();
        Description        = description;
        WorkflowTemplateId = workflowTemplateId;
        RetentionMonths    = retentionMonths;
    }

    public void Delete(Guid deletedBy)
    {
        DeletedAt = DateTimeOffset.UtcNow;
        DeletedBy = deletedBy;
    }
}
