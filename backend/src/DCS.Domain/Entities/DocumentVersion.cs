using DCS.Domain.Enums;

namespace DCS.Domain.Entities;

public class DocumentVersion
{
    public Guid Id { get; private set; }
    public Guid DocumentId { get; private set; }
    public int VersionMajor { get; private set; }
    public int VersionMinor { get; private set; }
    public DocumentState State { get; private set; }
    public string? ChangeSummary { get; private set; }
    public Guid? WorkflowInstanceId { get; private set; }
    public Guid CreatedBy { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? DeletedAt { get; private set; }

    public Document Document { get; private set; } = default!;
    public WorkflowInstance? WorkflowInstance { get; private set; }
    public ICollection<FileReference> FileReferences { get; private set; } = new List<FileReference>();

    public string VersionLabel => $"{VersionMajor}.{VersionMinor}";

    private DocumentVersion() { }

    public static DocumentVersion Create(Guid documentId, int major, int minor, string? changeSummary, Guid createdBy)
    {
        return new DocumentVersion
        {
            Id            = Guid.NewGuid(),
            DocumentId    = documentId,
            VersionMajor  = major,
            VersionMinor  = minor,
            State         = DocumentState.Draft,
            ChangeSummary = changeSummary,
            CreatedBy     = createdBy,
            CreatedAt     = DateTimeOffset.UtcNow,
        };
    }

    public void SetState(DocumentState newState) => State = newState;

    public void SetWorkflowInstance(Guid instanceId) => WorkflowInstanceId = instanceId;
}
