namespace DCS.Domain.Entities;

public class AuditLogEntry
{
    public Guid Id { get; private set; }
    public Guid? ActorId { get; private set; }
    public string ActorDisplayName { get; private set; } = default!;
    public string ActionType { get; private set; } = default!;
    public string ResourceType { get; private set; } = default!;
    public Guid ResourceId { get; private set; }
    public string? ResourceName { get; private set; }
    public string? BeforeState { get; private set; }
    public string? AfterState { get; private set; }
    public string CorrelationId { get; private set; } = default!;
    public string? IpAddress { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset RetainUntil { get; private set; }

    private AuditLogEntry() { }

    public static AuditLogEntry Create(
        Guid? actorId,
        string actorDisplayName,
        string actionType,
        string resourceType,
        Guid resourceId,
        string? resourceName,
        string? beforeState,
        string? afterState,
        string correlationId,
        string? ipAddress,
        int retentionMonths = 24)
    {
        var now = DateTimeOffset.UtcNow;
        return new AuditLogEntry
        {
            Id               = Guid.NewGuid(),
            ActorId          = actorId,
            ActorDisplayName = actorDisplayName,
            ActionType       = actionType,
            ResourceType     = resourceType,
            ResourceId       = resourceId,
            ResourceName     = resourceName,
            BeforeState      = beforeState,
            AfterState       = afterState,
            CorrelationId    = correlationId,
            IpAddress        = ipAddress,
            CreatedAt        = now,
            RetainUntil      = now.AddMonths(retentionMonths),
        };
    }

    // Audit log entries are intentionally immutable — no update methods.
}
