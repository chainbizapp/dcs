using DCS.Domain.Enums;
using DCS.Domain.ValueObjects;

namespace DCS.Domain.Entities;

public class Document
{
    public Guid Id { get; private set; }
    public string DocumentCode { get; private set; } = default!;
    public string Title { get; private set; } = default!;
    public Guid CategoryId { get; private set; }
    public Guid? DepartmentId { get; private set; }
    public Guid OwnerId { get; private set; }
    public string ConfidentialityLevel { get; private set; } = default!;
    public string[] Tags { get; private set; } = Array.Empty<string>();
    public Dictionary<string, string> Metadata { get; private set; } = new();
    public DateOnly? EffectiveDate { get; private set; }
    public DateOnly? ReviewDueDate { get; private set; }
    public DateOnly? RetentionExpiresAt { get; private set; }
    public Guid? ActiveVersionId { get; private set; }
    public DocumentState State { get; private set; }
    public Guid CreatedBy { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public DateTimeOffset? DeletedAt { get; private set; }
    public Guid? DeletedBy { get; private set; }

    public DocumentCategory Category { get; private set; } = default!;
    public Department? Department { get; private set; }
    public User Owner { get; private set; } = default!;
    public DocumentVersion? ActiveVersion { get; private set; }
    public ICollection<DocumentVersion> Versions { get; private set; } = new List<DocumentVersion>();

    private Document() { }

    public static Document Create(
        string documentCode,
        string title,
        Guid categoryId,
        Guid? departmentId,
        Guid ownerId,
        string confidentialityLevel,
        string[] tags,
        DateOnly? effectiveDate,
        DateOnly? reviewDueDate,
        int? retentionMonths,
        Guid createdBy)
    {
        var now = DateTimeOffset.UtcNow;
        return new Document
        {
            Id                  = Guid.NewGuid(),
            DocumentCode        = documentCode,
            Title               = title,
            CategoryId          = categoryId,
            DepartmentId        = departmentId,
            OwnerId             = ownerId,
            ConfidentialityLevel = confidentialityLevel,
            Tags                = tags,
            Metadata            = new Dictionary<string, string>(),
            EffectiveDate       = effectiveDate,
            ReviewDueDate       = reviewDueDate,
            RetentionExpiresAt  = retentionMonths.HasValue
                                    ? DateOnly.FromDateTime(now.AddMonths(retentionMonths.Value).Date)
                                    : null,
            State               = DocumentState.Draft,
            CreatedBy           = createdBy,
            CreatedAt           = now,
            UpdatedAt           = now,
        };
    }

    public void UpdateMetadata(
        string title,
        Guid? departmentId,
        string confidentialityLevel,
        string[] tags,
        DateOnly? effectiveDate,
        DateOnly? reviewDueDate)
    {
        Title                = title;
        DepartmentId         = departmentId;
        ConfidentialityLevel = confidentialityLevel;
        Tags                 = tags;
        EffectiveDate        = effectiveDate;
        ReviewDueDate        = reviewDueDate;
        UpdatedAt            = DateTimeOffset.UtcNow;
    }

    public void SetState(DocumentState newState)
    {
        State     = newState;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void SetActiveVersion(Guid versionId)
    {
        ActiveVersionId = versionId;
        UpdatedAt       = DateTimeOffset.UtcNow;
    }

    public void SetMetadata(Dictionary<string, string> metadata)
    {
        Metadata  = metadata ?? new();
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void SoftDelete(Guid deletedBy)
    {
        DeletedAt = DateTimeOffset.UtcNow;
        DeletedBy = deletedBy;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
