namespace DCS.Application.Common;

/// <summary>
/// Marker interface for MediatR requests that require specific permissions.
/// The <see cref="AuthorizationBehaviour{TRequest,TResponse}"/> pipeline behaviour
/// enforces this check before the handler executes.
/// </summary>
public interface IRequiresPermission
{
    /// <summary>One or more permission codes (OR semantics — user needs at least one).</summary>
    IReadOnlyList<string> RequiredPermissions { get; }
}
