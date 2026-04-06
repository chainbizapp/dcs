using DCS.Domain.Entities;

namespace DCS.Domain.Interfaces.Repositories;

public interface ISystemSettingRepository
{
    Task<List<SystemSetting>> GetAllAsync(CancellationToken ct = default);
    Task<SystemSetting?> GetByKeyAsync(string key, CancellationToken ct = default);
    Task UpdateAsync(SystemSetting setting, CancellationToken ct = default);
}
