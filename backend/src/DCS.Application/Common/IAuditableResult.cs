namespace DCS.Application.Common;

/// <summary>
/// Implemented by command results that can supply their own resource ID.
/// Allows AuditBehaviour to resolve the correct resource ID even when
/// it is not known at command construction time (e.g. create operations).
/// </summary>
public interface IAuditableResult
{
    Guid AuditResourceId { get; }
}
