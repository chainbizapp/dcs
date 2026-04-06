using DCS.Domain.Entities;
using DCS.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace DCS.Infrastructure.Persistence.Repositories;

public class SystemSettingRepository : ISystemSettingRepository
{
    private readonly DcsDbContext _db;

    public SystemSettingRepository(DcsDbContext db) => _db = db;

    public Task<List<SystemSetting>> GetAllAsync(CancellationToken ct = default)
        => _db.SystemSettings.OrderBy(s => s.Key).ToListAsync(ct);

    public Task<SystemSetting?> GetByKeyAsync(string key, CancellationToken ct = default)
        => _db.SystemSettings.FirstOrDefaultAsync(s => s.Key == key, ct);

    public Task UpdateAsync(SystemSetting setting, CancellationToken ct = default)
    {
        _db.SystemSettings.Update(setting);
        return Task.CompletedTask;
    }
}
