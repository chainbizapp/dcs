using DCS.Domain.Entities;
using DCS.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace DCS.Infrastructure.Persistence.Repositories;

public class NotificationRepository : INotificationRepository
{
    private readonly DcsDbContext _db;

    public NotificationRepository(DcsDbContext db) => _db = db;

    public Task<Notification?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => _db.Notifications.FirstOrDefaultAsync(n => n.Id == id, ct);

    public async Task<(IReadOnlyList<Notification> Items, int TotalCount, int UnreadCount)> GetForUserAsync(
        Guid recipientId,
        bool unreadOnly,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        var q = _db.Notifications.Where(n => n.RecipientId == recipientId);

        var unreadCount = await q.CountAsync(n => !n.IsRead, ct);

        if (unreadOnly)
            q = q.Where(n => !n.IsRead);

        var total = await q.CountAsync(ct);

        var items = await q
            .OrderByDescending(n => n.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (items, total, unreadCount);
    }

    public async Task AddAsync(Notification notification, CancellationToken ct = default)
    {
        await _db.Notifications.AddAsync(notification, ct);
    }

    public Task UpdateAsync(Notification notification, CancellationToken ct = default)
    {
        _db.Notifications.Update(notification);
        return Task.CompletedTask;
    }

    public async Task MarkAllReadAsync(Guid recipientId, CancellationToken ct = default)
    {
        await _db.Notifications
                 .Where(n => n.RecipientId == recipientId && !n.IsRead)
                 .ExecuteUpdateAsync(s => s
                     .SetProperty(n => n.IsRead, true)
                     .SetProperty(n => n.ReadAt, DateTimeOffset.UtcNow), ct);
    }
}
