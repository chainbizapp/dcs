using Microsoft.AspNetCore.Authorization;

namespace DCS.Api.Authorization;

/// <summary>
/// ASP.NET Core authorization requirement that checks whether the current user
/// holds at least one of the specified permission codes (via the "roles" claim injected
/// by <see cref="DCS.Api.Middleware.UserProvisioningMiddleware"/>).
/// </summary>
public class HasPermissionRequirement : IAuthorizationRequirement
{
    /// <summary>One or more permission codes (OR semantics).</summary>
    public IReadOnlyList<string> Permissions { get; }

    public HasPermissionRequirement(params string[] permissions)
        => Permissions = permissions;
}
