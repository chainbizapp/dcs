using DCS.Domain.Entities;

namespace DCS.Domain.Interfaces.Repositories;

public interface INotificationRepository
{
    Task<Notification?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<(IReadOnlyList<Notification> Items, int TotalCount, int UnreadCount)> GetForUserAsync(
        Guid recipientId,
        bool unreadOnly,
        int page,
        int pageSize,
        CancellationToken ct = default);
    Task AddAsync(Notification notification, CancellationToken ct = default);
    Task UpdateAsync(Notification notification, CancellationToken ct = default);
    Task MarkAllReadAsync(Guid recipientId, CancellationToken ct = default);
}
