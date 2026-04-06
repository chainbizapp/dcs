using DCS.Domain.Entities;
using DCS.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace DCS.Infrastructure.Persistence.Repositories;

public class RoleRepository : IRoleRepository
{
    private readonly DcsDbContext _db;

    public RoleRepository(DcsDbContext db) => _db = db;

    public Task<List<Role>> ListAllAsync(CancellationToken ct = default)
        => _db.Roles.IgnoreQueryFilters().OrderBy(r => r.Name).ToListAsync(ct);

    public Task<Role?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => _db.Roles.IgnoreQueryFilters().FirstOrDefaultAsync(r => r.Id == id, ct);

    public async Task AddAsync(Role role, CancellationToken ct = default)
        => await _db.Roles.AddAsync(role, ct);

    public Task UpdateAsync(Role role, CancellationToken ct = default)
    {
        _db.Roles.Update(role);
        return Task.CompletedTask;
    }

    public Task<bool> HasUsersAsync(Guid roleId, CancellationToken ct = default)
        => _db.UserRoles.AnyAsync(ur => ur.RoleId == roleId, ct);
}
