namespace DCS.Application.Interfaces;

public interface INotificationService
{
    Task SendInAppAsync(Guid recipientId, Guid? documentId, string eventType, string title, string message, CancellationToken ct = default);
    Task SendEmailAsync(string toEmail, string subject, string body, CancellationToken ct = default);
}
