namespace DCS.Application.Interfaces;

public interface IBackgroundJobService
{
    void EnqueueReviewReminder(Guid documentId, DateOnly reviewDueDate);
    void EnqueueRetentionExpiry(Guid documentId, DateOnly expiresAt);
}
