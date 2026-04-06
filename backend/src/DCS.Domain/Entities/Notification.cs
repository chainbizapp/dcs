namespace DCS.Domain.Entities;

public class Notification
{
    public Guid Id { get; private set; }
    public Guid RecipientId { get; private set; }
    public Guid? DocumentId { get; private set; }
    public string EventType { get; private set; } = default!;
    public string Title { get; private set; } = default!;
    public string Message { get; private set; } = default!;
    public bool IsRead { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? ReadAt { get; private set; }
    public DateTimeOffset? DismissedAt { get; private set; }

    public User Recipient { get; private set; } = default!;

    private Notification() { }

    public static Notification Create(Guid recipientId, Guid? documentId, string eventType, string title, string message)
    {
        return new Notification
        {
            Id          = Guid.NewGuid(),
            RecipientId = recipientId,
            DocumentId  = documentId,
            EventType   = eventType,
            Title       = title,
            Message     = message,
            IsRead      = false,
            CreatedAt   = DateTimeOffset.UtcNow,
        };
    }

    public void MarkRead()
    {
        IsRead = true;
        ReadAt = DateTimeOffset.UtcNow;
    }

    public void Dismiss() => DismissedAt = DateTimeOffset.UtcNow;
}
