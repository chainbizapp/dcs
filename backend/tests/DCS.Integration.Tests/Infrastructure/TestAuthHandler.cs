using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DCS.Integration.Tests.Infrastructure;

/// <summary>
/// Minimal test authentication handler. Reads identity from the Authorization header value:
/// Format: "userId|displayName|comma,separated,permissions"
/// </summary>
public class TestAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public TestAuthHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : base(options, logger, encoder) { }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("Authorization", out var headerValues))
            return Task.FromResult(AuthenticateResult.Fail("No Authorization header"));

        var header = headerValues.ToString();
        if (!header.StartsWith("Test "))
            return Task.FromResult(AuthenticateResult.Fail("Not a Test scheme"));

        var parts = header["Test ".Length..].Split('|');
        var userId      = parts.Length > 0 ? parts[0] : Guid.NewGuid().ToString();
        var displayName = parts.Length > 1 ? parts[1] : "Test User";
        var permissions = parts.Length > 2 ? parts[2].Split(',') : [];

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, userId),
            new("sub", userId),
            new("oid", userId),
            new("name", displayName),
        };

        claims.AddRange(permissions.Select(p => new Claim("roles", p)));

        var identity  = new ClaimsIdentity(claims, "Test");
        var principal = new ClaimsPrincipal(identity);
        var ticket    = new AuthenticationTicket(principal, "Test");

        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
