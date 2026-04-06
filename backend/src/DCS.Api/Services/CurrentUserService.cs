using DCS.Application.Interfaces;
using DCS.Domain.Interfaces.Repositories;

namespace DCS.Api.Services;

public class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IUserRepository _userRepo;

    public CurrentUserService(IHttpContextAccessor httpContextAccessor, IUserRepository userRepo)
    {
        _httpContextAccessor = httpContextAccessor;
        _userRepo            = userRepo;
    }

    private HttpContext Context =>
        _httpContextAccessor.HttpContext
        ?? throw new InvalidOperationException("No HTTP context available.");

    public Guid UserId
    {
        get
        {
            var sub = Context.User.FindFirst("sub")?.Value
                   ?? Context.User.FindFirst("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier")?.Value;

            if (string.IsNullOrEmpty(sub)) return Guid.Empty;

            // Resolve actual DB ID from the sub (Entra Subject)
            // We use .Result because this property is not async, but the context is scoped
            // and the repository likely has a cache or simple query.
            var user = _userRepo.GetByEntraSubjectAsync(sub).GetAwaiter().GetResult();
            return user?.Id ?? Guid.Empty;
        }
    }

    public string DisplayName =>
        Context.User.FindFirst("name")?.Value ?? "Unknown";

    public string? IpAddress =>
        Context.Connection.RemoteIpAddress?.ToString();

    public string CorrelationId =>
        Context.Items["CorrelationId"]?.ToString() ?? Guid.NewGuid().ToString("N");

    public IReadOnlyList<string> Permissions
    {
        get
        {
            // Priority 1: Check cached permissions from UserProvisioningMiddleware or previous access
            if (Context.Items.TryGetValue("UserPermissions", out var perms) && perms is IReadOnlyList<string> dbPerms)
            {
                return dbPerms;
            }

            // Priority 2: Force resolution from Database if we have a UserId
            var userId = UserId;
            if (userId != Guid.Empty)
            {
                var repoPerms = _userRepo.GetUserPermissionsAsync(userId).GetAwaiter().GetResult();
                Context.Items["UserPermissions"] = repoPerms;
                return repoPerms;
            }

            // Priority 3: Fallback to JWT Claims (Entra ID Roles)
            return Context.User.FindAll("roles")
                                .Select(c => c.Value)
                                .ToList();
        }
    }

    public bool HasPermission(string permission) =>
        Permissions.Contains(permission, StringComparer.OrdinalIgnoreCase);
}
