using DCS.Domain.Entities;
using DCS.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace DCS.Infrastructure.Persistence.Repositories;

public class UserRepository : IUserRepository
{
    private readonly DcsDbContext _db;

    public UserRepository(DcsDbContext db) => _db = db;

    public Task<User?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => _db.Users
              .Include(u => u.UserRoles)
              .ThenInclude(ur => ur.Role)
              .FirstOrDefaultAsync(u => u.Id == id, ct);

    public Task<User?> GetByEntraSubjectAsync(string entraSubject, CancellationToken ct = default)
        => _db.Users
              .Include(u => u.UserRoles)
              .ThenInclude(ur => ur.Role)
              .FirstOrDefaultAsync(u => u.EntraSubject == entraSubject, ct);

    public async Task<(IReadOnlyList<User> Items, int TotalCount)> SearchAsync(
        string? query,
        Guid? roleId,
        Guid? departmentId,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        var q = _db.Users
                   .Include(u => u.UserRoles)
                   .ThenInclude(ur => ur.Role)
                   .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query))
            q = q.Where(u => EF.Functions.ILike(u.DisplayName, $"%{query}%")
                           || EF.Functions.ILike(u.Email, $"%{query}%"));

        if (roleId.HasValue)
            q = q.Where(u => u.UserRoles.Any(ur => ur.RoleId == roleId.Value));

        if (departmentId.HasValue)
            q = q.Where(u => u.DepartmentId == departmentId.Value);

        var total = await q.CountAsync(ct);
        var items = await q.OrderBy(u => u.DisplayName)
                           .Skip((page - 1) * pageSize)
                           .Take(pageSize)
                           .ToListAsync(ct);

        return (items, total);
    }

    public async Task<IReadOnlyList<string>> GetUserPermissionsAsync(Guid userId, CancellationToken ct = default)
    {
        var roles = await _db.UserRoles
                             .Where(ur => ur.UserId == userId)
                             .Include(ur => ur.Role)
                             .Select(ur => ur.Role.Permissions)
                             .ToListAsync(ct);

        return roles.SelectMany(p => p).Distinct().ToList();
    }

    public async Task<string?> GetUserMaxConfidentialityLevelAsync(Guid userId, CancellationToken ct = default)
    {
        var permissions = await GetUserPermissionsAsync(userId, ct);

        if (permissions.Contains("read:restricted"))    return "restricted";
        if (permissions.Contains("read:confidential"))  return "confidential";
        if (permissions.Contains("read:internal"))      return "internal";
        return "public";
    }

    public async Task AddAsync(User user, CancellationToken ct = default)
    {
        await _db.Users.AddAsync(user, ct);
    }

    public Task UpdateAsync(User user, CancellationToken ct = default)
    {
        _db.Users.Update(user);
        return Task.CompletedTask;
    }

    public async Task AddRoleAsync(UserRole userRole, CancellationToken ct = default)
    {
        await _db.UserRoles.AddAsync(userRole, ct);
    }

    public async Task RemoveRoleAsync(Guid userId, Guid roleId, CancellationToken ct = default)
    {
        var ur = await _db.UserRoles
                          .FirstOrDefaultAsync(x => x.UserId == userId && x.RoleId == roleId, ct);
        if (ur is not null)
            _db.UserRoles.Remove(ur);
    }

    public Task<bool> UserHasRoleAsync(Guid userId, Guid roleId, CancellationToken ct = default)
        => _db.UserRoles.AnyAsync(ur => ur.UserId == userId && ur.RoleId == roleId, ct);

    public async Task<IReadOnlyList<User>> GetActiveUsersByDepartmentAsync(Guid departmentId, CancellationToken ct = default)
        => await _db.Users
                    .Where(u => u.IsActive && u.DepartmentId == departmentId)
                    .ToListAsync(ct);

    public async Task<IReadOnlyList<User>> GetAllActiveUsersAsync(CancellationToken ct = default)
        => await _db.Users
                    .Where(u => u.IsActive)
                    .ToListAsync(ct);
}
