using Microsoft.AspNetCore.Authorization;
using DCS.Domain.Interfaces.Repositories;
using System.Security.Claims;

namespace DCS.Api.Authorization;

/// <summary>
/// Evaluates <see cref="HasPermissionRequirement"/> by checking database-assigned permissions
/// for the authenticated Entra ID principal.
/// </summary>
public class HasPermissionHandler : AuthorizationHandler<HasPermissionRequirement>
{
    private readonly IUserRepository _userRepo;
    private readonly ILogger<HasPermissionHandler> _log;

    public HasPermissionHandler(IUserRepository userRepo, ILogger<HasPermissionHandler> log)
    {
        _userRepo = userRepo;
        _log = log;
    }

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        HasPermissionRequirement requirement)
    {
        if (context.User.Identity?.IsAuthenticated != true)
            return;

        var sub = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value
               ?? context.User.FindFirst("sub")?.Value;

        if (string.IsNullOrEmpty(sub))
            return;

        var user = await _userRepo.GetByEntraSubjectAsync(sub);
        if (user is null)
        {
            _log.LogWarning("Authenticated user {Sub} not found in database during permission check.", sub);
            return;
        }

        var permissions = await _userRepo.GetUserPermissionsAsync(user.Id);
        var permSet = permissions.ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (permSet.Contains("admin:all") ||
            requirement.Permissions.Any(p => permSet.Contains(p)))
        {
            context.Succeed(requirement);
        }
    }
}
