using DCS.Application.Interfaces;

namespace DCS.Infrastructure.Persistence;

public class UnitOfWork : IUnitOfWork
{
    private readonly DcsDbContext _db;

    public UnitOfWork(DcsDbContext db) => _db = db;

    public Task<int> SaveChangesAsync(CancellationToken ct = default)
        => _db.SaveChangesAsync(ct);
}
