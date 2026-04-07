using DCS.Application.Common;
using DCS.Application.Common.Exceptions;
using DCS.Application.Interfaces;
using DCS.Domain.Interfaces.Repositories;
using MediatR;

namespace DCS.Application.Admin.Commands;

public record UpdateSystemSettingCommand(string Key, string Value)
    : IRequest, IRequiresPermission
{
    public IReadOnlyList<string> RequiredPermissions => ["admin:all"];
}

public class UpdateSystemSettingCommandHandler : IRequestHandler<UpdateSystemSettingCommand>
{
    private static readonly HashSet<string> KnownKeys =
    [
        "storage.active_provider",
        "audit.retention_months",
        "notifications.reminder_days",
    ];

    private readonly ISystemSettingRepository _settings;
    private readonly IAuditLogRepository      _auditLog;
    private readonly ICurrentUserService      _currentUser;
    private readonly IUnitOfWork             _uow;

    public UpdateSystemSettingCommandHandler(
        ISystemSettingRepository settings,
        IAuditLogRepository      auditLog,
        ICurrentUserService      currentUser,
        IUnitOfWork             uow)
    {
        _settings    = settings;
        _auditLog    = auditLog;
        _currentUser = currentUser;
        _uow         = uow;
    }

    public async Task Handle(UpdateSystemSettingCommand request, CancellationToken ct)
    {
        var setting = await _settings.GetByKeyAsync(request.Key, ct)
                      ?? throw new NotFoundException("SystemSetting", request.Key);

        Validate(request.Key, request.Value);

        var oldValue = setting.Value;
        setting.Update(request.Value, _currentUser.UserId);
        await _settings.UpdateAsync(setting, ct);

        var audit = DCS.Domain.Entities.AuditLogEntry.Create(
            actorId:          _currentUser.UserId,
            actorDisplayName: _currentUser.DisplayName,
            actionType:       "SYSTEM_SETTING_CHANGED",
            resourceType:     "system_setting",
            resourceId:       Guid.Empty,
            resourceName:     request.Key,
            beforeState:      oldValue,
            afterState:       request.Value,
            correlationId:    _currentUser.CorrelationId,
            ipAddress:        _currentUser.IpAddress
        );
        await _auditLog.AddAsync(audit, ct);

        await _uow.SaveChangesAsync(ct);
    }

    private static void Validate(string key, string value)
    {
        switch (key)
        {
            case "storage.active_provider":
                if (value is not ("s3" or "sharepoint" or "local"))
                    throw new ArgumentException("storage.active_provider must be 's3', 'sharepoint', or 'local'.");
                break;

            case "audit.retention_months":
                if (!int.TryParse(value, out var months) || months < 24)
                    throw new ArgumentException("audit.retention_months must be an integer >= 24.");
                break;

            case "notifications.reminder_days":
                if (!int.TryParse(value, out var days) || days < 1 || days > 365)
                    throw new ArgumentException("notifications.reminder_days must be an integer 1–365.");
                break;
        }
    }
}
