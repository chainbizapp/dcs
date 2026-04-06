namespace DCS.Domain.Entities;

/// <summary>
/// Tracks the running number sequence for a specific Category and Department combination.
/// Used to generate document codes like POL-ISMS-001.
/// </summary>
public class DocumentSequence
{
    public Guid CategoryId { get; private set; }
    public Guid DepartmentId { get; private set; }
    public int LastNumber { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public DocumentCategory Category { get; private set; } = default!;
    public Department Department { get; private set; } = default!;

    private DocumentSequence() { }

    public static DocumentSequence Create(Guid categoryId, Guid departmentId)
    {
        return new DocumentSequence
        {
            CategoryId   = categoryId,
            DepartmentId = departmentId,
            LastNumber   = 0,
            UpdatedAt    = DateTimeOffset.UtcNow,
        };
    }

    public int Increment()
    {
        LastNumber++;
        UpdatedAt = DateTimeOffset.UtcNow;
        return LastNumber;
    }
}
