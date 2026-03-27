using System.Security.Claims;
using System.Text.Encodings.Web;
using Heimdall.Application.Interfaces.Persistence;
using Heimdall.Application.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace Heimdall.Api.Authentication;

public class ApiKeyAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    IServiceAccountRepository serviceAccountRepo,
    IApiKeyService apiKeyService)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "ApiKey";

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("Authorization", out var authHeader))
            return AuthenticateResult.NoResult();

        var header = authHeader.ToString();
        if (!header.StartsWith("ApiKey ", StringComparison.OrdinalIgnoreCase))
            return AuthenticateResult.NoResult();

        var rawKey = header["ApiKey ".Length..].Trim();
        if (string.IsNullOrWhiteSpace(rawKey))
            return AuthenticateResult.Fail("API key is empty.");

        var hashedKey = apiKeyService.HashApiKey(rawKey);
        var sa = await serviceAccountRepo.GetByHashedSecretAsync(hashedKey);

        if (sa is null)
            return AuthenticateResult.Fail("Invalid or revoked API key.");

        Claim[] claims =
        [
            new Claim(ClaimTypes.NameIdentifier, sa.Id.ToString()),
            new Claim("sa_vault_id", sa.VaultId.ToString()),
            new Claim("sa_type", sa.Type.ToString()),
        ];

        var identity = new ClaimsIdentity(claims, SchemeName);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, SchemeName);
        return AuthenticateResult.Success(ticket);
    }
}
