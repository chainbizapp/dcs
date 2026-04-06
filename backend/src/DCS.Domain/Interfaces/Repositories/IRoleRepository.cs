using DCS.Domain.Entities;

namespace DCS.Domain.Interfaces.Repositories;

public interface IRoleRepository
{
    Task<List<Role>> ListAllAsync(CancellationToken ct = default);
    Task<Role?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task AddAsync(Role role, CancellationToken ct = default);
    Task UpdateAsync(Role role, CancellationToken ct = default);
    Task<bool> HasUsersAsync(Guid roleId, CancellationToken ct = default);
}
