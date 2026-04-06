using DCS.Application.Interfaces;
using DCS.Domain.Interfaces.Repositories;
using MediatR;
using Microsoft.Extensions.Logging;

namespace DCS.Application.Documents.EventHandlers;

/// <summary>
/// Notification record fired after a document version is successfully submitted for review.
/// Published by <see cref="Commands.SubmitForReview.SubmitForReviewCommandHandler"/> after save.
/// </summary>
public record DocumentSubmittedNotification(
    Guid DocumentId,
    string DocumentCode,
    string DocumentTitle,
    Guid VersionId,
    string VersionLabel,
    Guid RequiredRoleId
) : INotification;

public class OnDocumentSubmittedHandler : INotificationHandler<DocumentSubmittedNotification>
{
    private readonly INotificationService _notifications;
    private readonly IUserRepository      _users;
    private readonly ILogger<OnDocumentSubmittedHandler> _logger;

    public OnDocumentSubmittedHandler(
        INotificationService notifications,
        IUserRepository      users,
        ILogger<OnDocumentSubmittedHandler> logger)
    {
        _notifications = notifications;
        _users         = users;
        _logger        = logger;
    }

    public async Task Handle(DocumentSubmittedNotification evt, CancellationToken ct)
    {
        // Notify all users who hold the role required for the first workflow step
        var (approvers, _) = await _users.SearchAsync(
            query:        null,
            roleId:       evt.RequiredRoleId,
            departmentId: null,
            page:         1,
            pageSize:     100,
            ct:           ct);

        foreach (var user in approvers)
        {
            try
            {
                await _notifications.SendInAppAsync(
                    recipientId: user.Id,
                    documentId:  evt.DocumentId,
                    eventType:   "DOCUMENT_SUBMITTED",
                    title:       $"Pending Approval: {evt.DocumentCode}",
                    message:     $"Document '{evt.DocumentTitle}' version {evt.VersionLabel} has been submitted for your review.",
                    ct:          ct);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to send submission notification to user {UserId}", user.Id);
            }
        }
    }
}
