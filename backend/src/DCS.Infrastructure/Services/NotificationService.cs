using DCS.Application.Interfaces;
using DCS.Domain.Entities;
using DCS.Domain.Interfaces.Repositories;
using Microsoft.Extensions.Logging;

namespace DCS.Infrastructure.Services;

/// <summary>
/// Persists in-app notifications to the database.
/// Email delivery is a stub — wire up a real email provider (SendGrid, SMTP, etc.) in future.
/// </summary>
public class NotificationService : INotificationService
{
    private readonly INotificationRepository _notifications;
    private readonly IUnitOfWork             _uow;
    private readonly ILogger<NotificationService> _logger;

    public NotificationService(
        INotificationRepository notifications,
        IUnitOfWork uow,
        ILogger<NotificationService> logger)
    {
        _notifications = notifications;
        _uow           = uow;
        _logger        = logger;
    }

    public async Task SendInAppAsync(
        Guid recipientId,
        Guid? documentId,
        string eventType,
        string title,
        string message,
        CancellationToken ct = default)
    {
        var notification = Notification.Create(recipientId, documentId, eventType, title, message);
        await _notifications.AddAsync(notification, ct);
        await _uow.SaveChangesAsync(ct);
    }

    public Task SendEmailAsync(string toEmail, string subject, string body, CancellationToken ct = default)
    {
        // Stub: log only. Replace with a real email provider in production.
        _logger.LogInformation(
            "Email stub — To: {To} | Subject: {Subject}",
            toEmail, subject);
        return Task.CompletedTask;
    }
}
