using DCS.Application.Interfaces;
using DCS.Domain.Entities;
using DCS.Domain.Interfaces.Repositories;
using DCS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace DCS.Infrastructure.BackgroundJobs;

/// <summary>
/// Hosted service that runs daily at 08:00 UTC.
/// Queries for Effective documents whose review_due_date falls within [today, today + reminder_days]
/// and creates in-app notifications for document owners.
/// Controlled by the environment flag REVIEW_JOB_ENABLED=true.
/// </summary>
public class ReviewReminderJob : BackgroundService
{
    private readonly IServiceScopeFactory      _scopeFactory;
    private readonly ILogger<ReviewReminderJob> _logger;
    private readonly bool _enabled;

    public ReviewReminderJob(
        IServiceScopeFactory       scopeFactory,
        ILogger<ReviewReminderJob> logger)
    {
        _scopeFactory = scopeFactory;
        _logger       = logger;
        _enabled      = string.Equals(
            Environment.GetEnvironmentVariable("REVIEW_JOB_ENABLED"),
            "true",
            StringComparison.OrdinalIgnoreCase);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_enabled)
        {
            _logger.LogInformation("ReviewReminderJob is disabled (REVIEW_JOB_ENABLED != true). Skipping.");
            return;
        }

        _logger.LogInformation("ReviewReminderJob started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            var now = DateTime.UtcNow;
            var todayAt8 = now.Date.AddHours(8);
            var nextRun  = now < todayAt8 ? todayAt8 : todayAt8.AddDays(1);

            _logger.LogDebug("ReviewReminderJob sleeping until {NextRun}", nextRun);

            try
            {
                await Task.Delay(nextRun - now, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }

            if (stoppingToken.IsCancellationRequested) break;

            await RunReminderJobAsync(stoppingToken);
        }

        _logger.LogInformation("ReviewReminderJob stopped.");
    }

    private async Task RunReminderJobAsync(CancellationToken ct)
    {
        _logger.LogInformation("ReviewReminderJob executing at {Time}", DateTimeOffset.UtcNow);

        using var scope = _scopeFactory.CreateScope();
        var db               = scope.ServiceProvider.GetRequiredService<DcsDbContext>();
        var dashboardRepo    = scope.ServiceProvider.GetRequiredService<IDashboardRepository>();
        var notificationRepo = scope.ServiceProvider.GetRequiredService<INotificationRepository>();
        var auditRepo        = scope.ServiceProvider.GetRequiredService<IAuditLogRepository>();
        var uow              = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        // Read reminder_days from system_settings
        int reminderDays = 14;
        var setting = await db.SystemSettings.FirstOrDefaultAsync(s => s.Key == "notifications.reminder_days", ct);
        if (setting is not null && int.TryParse(setting.Value, out var parsed))
            reminderDays = parsed;

        var dueDocs = await dashboardRepo.GetDocumentsDueForReminderAsync(reminderDays, ct);
        _logger.LogInformation("ReviewReminderJob found {Count} documents due for review reminder.", dueDocs.Count);

        foreach (var doc in dueDocs)
        {
            var notification = Notification.Create(
                doc.OwnerId,
                doc.DocumentId,
                "REVIEW_REMINDER_SENT",
                $"Review Due: {doc.DocumentCode}",
                $"Document '{doc.Title}' ({doc.DocumentCode}) is due for review on {doc.ReviewDueDate:yyyy-MM-dd}."
            );
            await notificationRepo.AddAsync(notification, ct);

            var auditEntry = AuditLogEntry.Create(
                actorId:           null,
                actorDisplayName:  "System (ReviewReminderJob)",
                actionType:        "REVIEW_REMINDER_SENT",
                resourceType:      "document",
                resourceId:        doc.DocumentId,
                resourceName:      doc.DocumentId.ToString(),
                beforeState:       null,
                afterState:        null,
                correlationId:     Guid.NewGuid().ToString(),
                ipAddress:         null
            );
            await auditRepo.AddAsync(auditEntry, ct);
        }

        if (dueDocs.Count > 0)
        {
            await uow.SaveChangesAsync(ct);
            _logger.LogInformation("ReviewReminderJob sent {Count} notifications.", dueDocs.Count);
        }
    }
}
