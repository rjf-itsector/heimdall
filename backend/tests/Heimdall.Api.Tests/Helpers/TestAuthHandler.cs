using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Heimdall.Api.Tests.Helpers;

public class TestAuthHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "TestScheme";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("X-Test-Auth", out _))
            return Task.FromResult(AuthenticateResult.NoResult());

        var userId = Request.Headers.TryGetValue("X-Test-UserId", out var rawUserId)
            ? rawUserId.ToString()
            : Guid.NewGuid().ToString();

        var orgId = Request.Headers.TryGetValue("X-Test-OrgId", out var rawOrgId)
            ? rawOrgId.ToString()
            : Guid.NewGuid().ToString();

        var isOrgAdmin = Request.Headers.TryGetValue("X-Test-IsOrgAdmin", out var rawIsOrgAdmin)
            && string.Equals(rawIsOrgAdmin.ToString(), "true", StringComparison.OrdinalIgnoreCase);

        var claims = new List<Claim>
        {
            new("uid", userId),
            new("orgId", orgId),
            new(ClaimTypes.NameIdentifier, "sub|test"),
        };

        if (isOrgAdmin)
            claims.Add(new Claim("isOrgAdmin", "true"));

        var identity = new ClaimsIdentity(claims, SchemeName);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, SchemeName);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
