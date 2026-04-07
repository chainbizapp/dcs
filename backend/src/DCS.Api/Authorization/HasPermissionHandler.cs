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
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ILogger<HasPermissionHandler> _log;

    public HasPermissionHandler(
        IUserRepository userRepo,
        IHttpContextAccessor httpContextAccessor,
        ILogger<HasPermissionHandler> log)
    {
        _userRepo            = userRepo;
        _httpContextAccessor = httpContextAccessor;
        _log                 = log;
    }

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        HasPermissionRequirement requirement)
    {
        if (context.User.Identity?.IsAuthenticated != true)
            return;

        // Primary: use permissions cached by UserProvisioningMiddleware.
        // This avoids an extra DB round-trip AND guarantees the same claim/user
        // resolution that the middleware used (prevents "sub" vs "oid" mismatch).
        var httpContext = _httpContextAccessor.HttpContext;
        IReadOnlyList<string> permissions;

        if (httpContext?.Items.TryGetValue("UserPermissions", out var cached) == true
            && cached is IReadOnlyList<string> cachedPerms)
        {
            permissions = cachedPerms;
        }
        else
        {
            // Fallback: re-resolve from DB using the same claim order as UserProvisioningMiddleware
            // ("sub" first, then the NameIdentifier which Microsoft.Identity.Web maps to "oid").
            var sub = context.User.FindFirst("sub")?.Value
                   ?? context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrEmpty(sub))
                return;

            var user = await _userRepo.GetByEntraSubjectAsync(sub);
            if (user is null)
            {
                _log.LogWarning("Authenticated user {Sub} not found in database during permission check.", sub);
                return;
            }

            permissions = await _userRepo.GetUserPermissionsAsync(user.Id);
        }

        var permSet = permissions.ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (permSet.Contains("admin:all") ||
            requirement.Permissions.Any(p => permSet.Contains(p)))
        {
            context.Succeed(requirement);
        }
    }
}
