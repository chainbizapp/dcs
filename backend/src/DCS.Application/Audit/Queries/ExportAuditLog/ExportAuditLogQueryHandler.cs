using System.Globalization;
using CsvHelper;
using DCS.Application.Interfaces;
using DCS.Domain.Interfaces.Repositories;
using MediatR;

namespace DCS.Application.Audit.Queries.ExportAuditLog;

public class ExportAuditLogQueryHandler : IRequestHandler<ExportAuditLogQuery, ExportAuditLogResult>
{
    private readonly IAuditLogRepository _auditLog;
    private readonly ICurrentUserService _currentUser;

    public ExportAuditLogQueryHandler(IAuditLogRepository auditLog, ICurrentUserService currentUser)
    {
        _auditLog    = auditLog;
        _currentUser = currentUser;
    }

    public async Task<ExportAuditLogResult> Handle(ExportAuditLogQuery request, CancellationToken ct)
    {
        if (!_currentUser.HasPermission("admin:all") &&
            !_currentUser.HasPermission("audit:export"))
        {
            throw new UnauthorizedAccessException("Insufficient permission to export audit log.");
        }

        var entries = await _auditLog.QueryForExportAsync(
            request.DocumentId,
            request.ActorId,
            request.ActionType,
            request.ResourceType,
            request.From,
            request.To,
            ct);

        var ms = new MemoryStream();
        await using (var writer = new StreamWriter(ms, leaveOpen: true))
        await using (var csv = new CsvWriter(writer, CultureInfo.InvariantCulture))
        {
            // Write header
            csv.WriteField("Id");
            csv.WriteField("ActorId");
            csv.WriteField("ActorDisplayName");
            csv.WriteField("ActionType");
            csv.WriteField("ResourceType");
            csv.WriteField("ResourceId");
            csv.WriteField("CorrelationId");
            csv.WriteField("IpAddress");
            csv.WriteField("CreatedAt");
            csv.WriteField("BeforeState");
            csv.WriteField("AfterState");
            await csv.NextRecordAsync();

            foreach (var entry in entries)
            {
                csv.WriteField(entry.Id);
                csv.WriteField(entry.ActorId?.ToString() ?? string.Empty);
                csv.WriteField(entry.ActorDisplayName);
                csv.WriteField(entry.ActionType);
                csv.WriteField(entry.ResourceType);
                csv.WriteField(entry.ResourceId);
                csv.WriteField(entry.CorrelationId);
                csv.WriteField(entry.IpAddress ?? string.Empty);
                csv.WriteField(entry.CreatedAt.ToString("o"));
                csv.WriteField(entry.BeforeState ?? string.Empty);
                csv.WriteField(entry.AfterState ?? string.Empty);
                await csv.NextRecordAsync();
            }

            await writer.FlushAsync(ct);
        }

        ms.Position = 0;

        var fileName = $"audit-export-{DateTimeOffset.UtcNow:yyyyMMdd-HHmmss}.csv";
        return new ExportAuditLogResult(ms, fileName);
    }
}
