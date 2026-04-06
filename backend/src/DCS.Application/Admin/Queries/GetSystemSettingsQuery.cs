using DCS.Domain.Interfaces.Repositories;
using MediatR;

namespace DCS.Application.Admin.Queries;

public record GetSystemSettingsQuery : IRequest<List<SystemSettingDto>>;

public record SystemSettingDto(string Key, string Value, string? Description);

public class GetSystemSettingsQueryHandler : IRequestHandler<GetSystemSettingsQuery, List<SystemSettingDto>>
{
    private readonly ISystemSettingRepository _settings;

    public GetSystemSettingsQueryHandler(ISystemSettingRepository settings) => _settings = settings;

    public async Task<List<SystemSettingDto>> Handle(GetSystemSettingsQuery request, CancellationToken ct)
    {
        var items = await _settings.GetAllAsync(ct);
        return items.Select(s => new SystemSettingDto(s.Key, s.Value, s.Description)).ToList();
    }
}
