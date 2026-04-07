using DCS.Domain.Entities;
using DCS.Domain.Enums;
using DCS.Domain.Interfaces.Repositories;
using DCS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DCS.Api.Middleware;

/// <summary>
/// After JWT authentication, ensures the authenticated Entra ID principal has a
/// corresponding local user record. Creates one on first login (auto-provisioning)
/// and assigns the System Administrator role so the user can act immediately.
/// </summary>
public class UserProvisioningMiddleware
{
    private readonly RequestDelegate _next;

    public UserProvisioningMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(
        HttpContext context,
        IUserRepository userRepo,
        DcsDbContext db,
        ILogger<UserProvisioningMiddleware> log)
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            var sub = context.User.FindFirst("sub")?.Value
                   ?? context.User.FindFirst("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier")?.Value;

            if (!string.IsNullOrEmpty(sub))
            {
                var user = await userRepo.GetByEntraSubjectAsync(sub);
                var displayName = context.User.FindFirst("name")?.Value ?? "Unknown User";
                var email = context.User.FindFirst("preferred_username")?.Value
                           ?? context.User.FindFirst("email")?.Value
                           ?? sub;

                if (user is null)
                {
                    var accountTypeRaw = context.User.FindFirst("acct")?.Value;
                    var accountType = accountTypeRaw == "1"
                        ? AccountType.Personal
                        : AccountType.Organizational;

                    var adminRole = await db.Roles
                        .IgnoreQueryFilters()
                        .FirstOrDefaultAsync(r => r.Name == "System Administrator");

                    user = User.Create(sub, displayName, email, accountType);
                    await db.Users.AddAsync(user);
                    if (adminRole is not null)
                    {
                        var userRole = UserRole.Create(user.Id, adminRole.Id, user.Id);
                        await db.UserRoles.AddAsync(userRole);
                    }
                    log.LogInformation("Auto-provisioned user {Sub} ({DisplayName})", sub, displayName);
                }
                else
                {
                    // Ensure existing users have the System Administrator role (self-repair for dev/admins)
                    // Use a more robust check that doesn't rely on eager loading of Role property
                    var isAdmin = await db.UserRoles.AnyAsync(ur => ur.UserId == user.Id && ur.Role.NormalizedName == "SYSTEM ADMINISTRATOR");
                    if (!isAdmin)
                    {
                        var adminRole = await db.Roles
                            .IgnoreQueryFilters()
                            .FirstOrDefaultAsync(r => r.NormalizedName == "SYSTEM ADMINISTRATOR");
                        
                        if (adminRole is not null)
                        {
                            var userRole = UserRole.Create(user.Id, adminRole.Id, user.Id);
                            await db.UserRoles.AddAsync(userRole);
                            log.LogInformation("Assigned System Administrator role to user {Email} (Auto-repair)", email);
                        }
                    }
                }

                await db.SaveChangesAsync();
                
                // Cache database permissions in HttpContext.Items for the CurrentUserService to pick up
                var perms = await userRepo.GetUserPermissionsAsync(user.Id);
                context.Items["UserPermissions"] = perms;
                log.LogInformation("User {Email} permissions: {Perms}", email, string.Join(", ", perms));
            }
        }

        await _next(context);
    }
}
