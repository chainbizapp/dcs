using System.Net;
using System.Net.Mail;
using DCS.Application.Interfaces;
using DCS.Domain.Entities;
using DCS.Domain.Interfaces.Repositories;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace DCS.Infrastructure.Services;

/// <summary>
/// Persists in-app notifications and delivers emails via SMTP.
/// Email is optional: if Email:SmtpHost is empty or missing the service logs only.
/// </summary>
public class NotificationService : INotificationService
{
    private readonly INotificationRepository      _notifications;
    private readonly IUnitOfWork                  _uow;
    private readonly ILogger<NotificationService> _logger;
    private readonly EmailSettings                _email;

    public NotificationService(
        INotificationRepository notifications,
        IUnitOfWork uow,
        ILogger<NotificationService> logger,
        IConfiguration configuration)
    {
        _notifications = notifications;
        _uow           = uow;
        _logger        = logger;
        _email         = EmailSettings.From(configuration);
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

    public async Task SendEmailAsync(string toEmail, string subject, string body, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(_email.SmtpHost))
        {
            _logger.LogDebug("Email skipped (no SMTP host configured) — To: {To} | Subject: {Subject}", toEmail, subject);
            return;
        }

        try
        {
            using var client = BuildSmtpClient();
            using var mail   = new MailMessage
            {
                From       = new MailAddress(_email.FromAddress, _email.FromName),
                Subject    = subject,
                Body       = body,
                IsBodyHtml = true,
            };
            mail.To.Add(toEmail);

            await client.SendMailAsync(mail, ct);
            _logger.LogInformation("Email sent — To: {To} | Subject: {Subject}", toEmail, subject);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send email — To: {To} | Subject: {Subject}", toEmail, subject);
        }
    }

    private SmtpClient BuildSmtpClient()
    {
        var client = new SmtpClient(_email.SmtpHost, _email.SmtpPort)
        {
            EnableSsl             = _email.EnableSsl,
            DeliveryMethod        = SmtpDeliveryMethod.Network,
            UseDefaultCredentials = false,
        };

        if (!string.IsNullOrWhiteSpace(_email.Username))
            client.Credentials = new NetworkCredential(_email.Username, _email.Password);

        return client;
    }

    // ── Inner config record ───────────────────────────────────────────────────

    private sealed record EmailSettings(
        string SmtpHost,
        int    SmtpPort,
        bool   EnableSsl,
        string Username,
        string Password,
        string FromAddress,
        string FromName)
    {
        public static EmailSettings From(IConfiguration cfg) => new(
            SmtpHost:    cfg["Email:SmtpHost"]    ?? string.Empty,
            SmtpPort:    int.TryParse(cfg["Email:SmtpPort"], out var p) ? p : 587,
            EnableSsl:   !string.Equals(cfg["Email:EnableSsl"], "false", StringComparison.OrdinalIgnoreCase),
            Username:    cfg["Email:Username"]    ?? string.Empty,
            Password:    cfg["Email:Password"]    ?? string.Empty,
            FromAddress: cfg["Email:FromAddress"] ?? "noreply@dcs.local",
            FromName:    cfg["Email:FromName"]    ?? "Document Control System");
    }
}
