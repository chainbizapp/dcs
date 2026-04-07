using DCS.Domain.Entities;

namespace DCS.Domain.Interfaces.Repositories;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<User?> GetByEntraSubjectAsync(string entraSubject, CancellationToken ct = default);
    Task<(IReadOnlyList<User> Items, int TotalCount)> SearchAsync(
        string? query,
        Guid? roleId,
        Guid? departmentId,
        int page,
        int pageSize,
        CancellationToken ct = default);
    Task<IReadOnlyList<string>> GetUserPermissionsAsync(Guid userId, CancellationToken ct = default);
    Task<string?> GetUserMaxConfidentialityLevelAsync(Guid userId, CancellationToken ct = default);
    Task AddAsync(User user, CancellationToken ct = default);
    Task UpdateAsync(User user, CancellationToken ct = default);
    Task AddRoleAsync(UserRole userRole, CancellationToken ct = default);
    Task RemoveRoleAsync(Guid userId, Guid roleId, CancellationToken ct = default);
    Task<bool> UserHasRoleAsync(Guid userId, Guid roleId, CancellationToken ct = default);

    /// <summary>All active users whose DepartmentId matches the given department.</summary>
    Task<IReadOnlyList<User>> GetActiveUsersByDepartmentAsync(Guid departmentId, CancellationToken ct = default);

    /// <summary>All active, non-deleted users (used for broadcast notifications / digest emails).</summary>
    Task<IReadOnlyList<User>> GetAllActiveUsersAsync(CancellationToken ct = default);
}
