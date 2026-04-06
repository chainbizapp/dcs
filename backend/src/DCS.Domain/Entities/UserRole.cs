namespace DCS.Domain.Entities;

public class UserRole
{
    public Guid UserId { get; private set; }
    public Guid RoleId { get; private set; }
    public Guid AssignedBy { get; private set; }
    public DateTimeOffset AssignedAt { get; private set; }

    public User User { get; private set; } = default!;
    public Role Role { get; private set; } = default!;

    private UserRole() { }

    public static UserRole Create(Guid userId, Guid roleId, Guid assignedBy)
    {
        return new UserRole
        {
            UserId     = userId,
            RoleId     = roleId,
            AssignedBy = assignedBy,
            AssignedAt = DateTimeOffset.UtcNow,
        };
    }
}
