namespace DCS.Domain.Entities;

public class Department
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = default!;
    public string Code { get; private set; } = default!;
    public string? Description { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public Guid CreatedBy { get; private set; }
    public DateTimeOffset? DeletedAt { get; private set; }
    public Guid? DeletedBy { get; private set; }

    private Department() { }

    public static Department Create(string name, string code, string? description, Guid createdBy)
    {
        return new Department
        {
            Id          = Guid.NewGuid(),
            Name        = name,
            Code        = code.ToUpperInvariant(),
            Description = description,
            CreatedBy   = createdBy,
            CreatedAt   = DateTimeOffset.UtcNow,
        };
    }

    public void Update(string name, string code, string? description)
    {
        Name        = name;
        Code        = code.ToUpperInvariant();
        Description = description;
    }

    public void Delete(Guid deletedBy)
    {
        DeletedAt = DateTimeOffset.UtcNow;
        DeletedBy = deletedBy;
    }
}
