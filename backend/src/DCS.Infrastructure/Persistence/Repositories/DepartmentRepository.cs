using DCS.Domain.Entities;
using DCS.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace DCS.Infrastructure.Persistence.Repositories;

public class DepartmentRepository : IDepartmentRepository
{
    private readonly DcsDbContext _db;

    public DepartmentRepository(DcsDbContext db) => _db = db;

    public Task<Department?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => _db.Departments.FirstOrDefaultAsync(d => d.Id == id, ct);

    public Task<List<Department>> ListAllAsync(CancellationToken ct = default)
        => _db.Departments.OrderBy(d => d.Name).ToListAsync(ct);

    public async Task AddAsync(Department department, CancellationToken ct = default)
        => await _db.Departments.AddAsync(department, ct);

    public Task UpdateAsync(Department department, CancellationToken ct = default)
    {
        _db.Departments.Update(department);
        return Task.CompletedTask;
    }
}
