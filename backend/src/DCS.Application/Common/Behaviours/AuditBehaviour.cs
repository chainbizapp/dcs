using DCS.Application.Interfaces;
using DCS.Domain.Entities;
using DCS.Domain.Interfaces.Repositories;
using MediatR;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace DCS.Application.Common.Behaviours;

/// <summary>
/// Marker interface for requests that should be captured in the audit log.
/// </summary>
public interface IAuditableRequest
{
    string AuditActionType  { get; }
    string AuditResourceType { get; }
    Guid   AuditResourceId   { get; }
    string? AuditResourceName => null;
    string? AuditBeforeState { get; }
}

/// <summary>
/// Marker interface for response objects that carry audit data (e.g. created ID)
/// </summary>
public interface IAuditableResult
{
    Guid AuditResourceId { get; }
    string? AuditResourceName { get; }
}

/// <summary>
/// MediatR pipeline behaviour that writes an audit log entry for any request
/// implementing <see cref="IAuditableRequest"/>.
/// </summary>
public class AuditBehaviour<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly ICurrentUserService  _currentUser;
    private readonly IAuditLogRepository  _auditLog;
    private readonly ILogger<AuditBehaviour<TRequest, TResponse>> _log;

    public AuditBehaviour(
        ICurrentUserService currentUser,
        IAuditLogRepository auditLog,
        ILogger<AuditBehaviour<TRequest, TResponse>> log)
    {
        _currentUser = currentUser;
        _auditLog    = auditLog;
        _log         = log;
    }

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken ct)
    {
        var result = await next(ct);

        if (request is IAuditableRequest auditable)
        {
            try
            {
                var afterState = result is not null
                    ? JsonSerializer.Serialize(result)
                    : null;

                // If the command doesn't know its own resource ID/Name yet (e.g. create),
                // fall back to the result if it implements IAuditableResult.
                var resourceId = auditable.AuditResourceId != Guid.Empty
                    ? auditable.AuditResourceId
                    : (result is IAuditableResult ar ? ar.AuditResourceId : Guid.Empty);

                var resourceName = !string.IsNullOrEmpty(auditable.AuditResourceName)
                    ? auditable.AuditResourceName
                    : (result is IAuditableResult arName ? arName.AuditResourceName : null);

                var retentionMonths = 24; // default; override from SystemSettings at use-case level

                var entry = AuditLogEntry.Create(
                    _currentUser.UserId,
                    _currentUser.DisplayName,
                    auditable.AuditActionType,
                    auditable.AuditResourceType,
                    resourceId,
                    resourceName,
                    auditable.AuditBeforeState,
                    afterState,
                    _currentUser.CorrelationId,
                    _currentUser.IpAddress,
                    retentionMonths);

                await _auditLog.AddAsync(entry, ct);
            }
            catch (Exception ex)
            {
                // Audit failure must never break the primary operation
                _log.LogError(ex, "Failed to write audit log for {Action} on {Resource}:{Id}",
                    auditable.AuditActionType, auditable.AuditResourceType, auditable.AuditResourceId);
            }
        }

        return result;
    }
}
