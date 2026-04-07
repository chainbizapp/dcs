namespace DCS.Domain.Entities;

public class Role
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = default!;
    public string NormalizedName { get; private set; } = default!;
    public string? Description { get; private set; }
    public List<string> Permissions { get; private set; } = new();
    public bool IsSystem { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public Guid CreatedBy { get; private set; }

    public ICollection<UserRole> UserRoles { get; private set; } = new List<UserRole>();

    private Role() { }

    public static Role Create(string name, string? description, IEnumerable<string> permissions, Guid createdBy, bool isSystem = false)
    {
        return new Role
        {
            Id             = Guid.NewGuid(),
            Name           = name,
            NormalizedName = name.ToUpperInvariant(),
            Description    = description,
            Permissions    = permissions.ToList(),
            IsSystem       = isSystem,
            CreatedBy      = createdBy,
            CreatedAt      = DateTimeOffset.UtcNow,
        };
    }

    public void Update(string name, string? description, IEnumerable<string> permissions)
    {
        Name           = name;
        NormalizedName = name.ToUpperInvariant();
        Description    = description;
        Permissions    = permissions.ToList();
    }
}
