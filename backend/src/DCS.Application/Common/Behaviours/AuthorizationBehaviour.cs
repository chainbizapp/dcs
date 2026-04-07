using DCS.Application.Interfaces;
using MediatR;

namespace DCS.Application.Common.Behaviours;

/// <summary>
/// MediatR pipeline behaviour that enforces permission checks for requests
/// implementing <see cref="IRequiresPermission"/>.
/// Throws <see cref="UnauthorizedAccessException"/> when the caller lacks all required permissions.
/// </summary>
public class AuthorizationBehaviour<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly ICurrentUserService _currentUser;

    public AuthorizationBehaviour(ICurrentUserService currentUser)
        => _currentUser = currentUser;

    public Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken ct)
    {
        if (request is IRequiresPermission guarded)
        {
            var required = guarded.RequiredPermissions;

            // admin:all overrides every specific permission
            if (_currentUser.HasPermission("admin:all"))
            {
                return next(ct);
            }

            bool hasAny = required.Any(p => _currentUser.HasPermission(p));
            if (!hasAny)
            {
                throw new UnauthorizedAccessException(
                    $"You do not have permission to perform this action. " +
                    $"User: {_currentUser.DisplayName} (ID: {_currentUser.UserId}), " +
                    $"Permissions: [{string.Join(", ", _currentUser.Permissions)}], " +
                    $"Required: [{string.Join(", ", required)}].");
            }
        }

        return next(ct);
    }
}
