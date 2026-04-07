using DCS.Domain.Enums;

namespace DCS.Domain.Entities;

public class User
{
    public Guid Id { get; private set; }
    public string EntraSubject { get; private set; } = default!;
    public string DisplayName { get; private set; } = default!;
    public string? Alias { get; private set; }
    public string Email { get; private set; } = default!;
    public string? Position { get; private set; }
    public string? PhoneNumber { get; private set; }
    public string? NotificationEmail { get; private set; }
    public AccountType AccountType { get; private set; }
    public Guid? DepartmentId { get; private set; }
    public bool IsActive { get; private set; }
    public DateTimeOffset? LastLoginAt { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? DeletedAt { get; private set; }
    public Guid? DeletedBy { get; private set; }

    public ICollection<UserRole> UserRoles { get; private set; } = new List<UserRole>();

    private User() { }

    public static User Create(string entraSubject, string displayName, string email, AccountType accountType)
    {
        return new User
        {
            Id            = Guid.NewGuid(),
            EntraSubject  = entraSubject,
            DisplayName   = displayName,
            Email         = email,
            AccountType   = accountType,
            IsActive      = true,
            CreatedAt     = DateTimeOffset.UtcNow,
        };
    }

    public void UpdateProfile(string displayName, string email)
    {
        DisplayName = displayName;
        Email       = email;
    }
    
    public void UpdateDetails(string position, string? phoneNumber, string? notificationEmail, Guid? departmentId, string? alias)
    {
        Position          = position;
        PhoneNumber       = phoneNumber;
        NotificationEmail = notificationEmail;
        DepartmentId      = departmentId;
        Alias             = alias;
    }

    public void RecordLogin() => LastLoginAt = DateTimeOffset.UtcNow;

    public void Deactivate(Guid deletedBy)
    {
        IsActive  = false;
        DeletedAt = DateTimeOffset.UtcNow;
        DeletedBy = deletedBy;
    }

    public void AssignDepartment(Guid departmentId) => DepartmentId = departmentId;
}
