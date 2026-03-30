using System.IdentityModel.Tokens.Jwt;
using Heimdall.Api.Authentication;
using Heimdall.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Heimdall.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(
    SessionProtector protector,
    IHttpClientFactory httpClientFactory,
    IOptions<OidcSettings> oidcSettings,
    IOptions<SessionCookieOptions> sessionOptions,
    ILogger<AuthController> logger) : ControllerBase
{
    private readonly OidcSettings _oidc = oidcSettings.Value;
    private readonly SessionCookieOptions _session = sessionOptions.Value;

    [HttpPost("callback")]
    public async Task<IActionResult> Callback([FromBody] AuthCallbackRequest request, CancellationToken ct)
    {
        var client = httpClientFactory.CreateClient("keycloak");
        var tokenEndpoint = $"{_oidc.Authority}/protocol/openid-connect/token";

        var body = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "authorization_code",
            ["client_id"] = "heimdall-frontend",
            ["redirect_uri"] = request.RedirectUri,
            ["code"] = request.Code,
            ["code_verifier"] = request.CodeVerifier,
        });

        var response = await client.PostAsync(tokenEndpoint, body, ct);
        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync(ct);
            logger.LogWarning("OIDC token exchange failed: {StatusCode} {Error}", response.StatusCode, error);
            return Unauthorized(new { error = "Token exchange failed" });
        }

        var tokenData = await response.Content.ReadFromJsonAsync<SessionCookieMiddleware.KeycloakTokenResponse>(ct);
        if (tokenData is null || string.IsNullOrEmpty(tokenData.access_token))
        {
            return Unauthorized(new { error = "Invalid token response" });
        }

        var now = DateTimeOffset.UtcNow;
        var payload = new SessionPayload
        {
            AccessToken = tokenData.access_token,
            RefreshToken = tokenData.refresh_token ?? string.Empty,
            IdToken = tokenData.id_token ?? string.Empty,
            AccessTokenExpiry = now.AddSeconds(tokenData.expires_in),
            SessionStart = now,
            LastActivity = now,
        };

        WriteSessionCookie(protector.Protect(payload));

        var claims = ExtractUserClaims(tokenData.access_token);
        return Ok(claims);
    }

    [HttpGet("session")]
    public IActionResult GetSession()
    {
        var cookieValue = ReadSessionCookie();
        if (cookieValue is null)
        {
            return Unauthorized(new { error = "No session" });
        }

        var payload = protector.Unprotect(cookieValue);
        if (payload is null)
        {
            ClearSessionCookie();
            return Unauthorized(new { error = "Invalid session" });
        }

        // Check absolute session maximum
        var maxLifetime = TimeSpan.FromHours(_session.MaxSessionHours);
        if (DateTimeOffset.UtcNow - payload.SessionStart > maxLifetime)
        {
            ClearSessionCookie();
            return Unauthorized(new { error = "Session expired" });
        }

        // Check idle timeout
        var idleTimeout = TimeSpan.FromMinutes(_session.IdleTimeoutMinutes);
        if (DateTimeOffset.UtcNow - payload.LastActivity > idleTimeout)
        {
            ClearSessionCookie();
            return Unauthorized(new { error = "Session idle timeout" });
        }

        // Update last activity
        payload.LastActivity = DateTimeOffset.UtcNow;
        WriteSessionCookie(protector.Protect(payload));

        var claims = ExtractUserClaims(payload.AccessToken);
        return Ok(claims);
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        var cookieValue = ReadSessionCookie();
        string? idToken = null;

        if (cookieValue is not null)
        {
            var payload = protector.Unprotect(cookieValue);
            idToken = payload?.IdToken;
        }

        ClearSessionCookie();

        // Revoke session at Keycloak if we have an ID token
        if (!string.IsNullOrEmpty(idToken))
        {
            try
            {
                var client = httpClientFactory.CreateClient("keycloak");
                var logoutEndpoint = $"{_oidc.Authority}/protocol/openid-connect/logout";
                var body = new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["client_id"] = "heimdall-frontend",
                    ["id_token_hint"] = idToken,
                });
                await client.PostAsync(logoutEndpoint, body, ct);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Failed to revoke Keycloak session during logout");
            }
        }

        return Ok(new { message = "Logged out" });
    }

    private static object ExtractUserClaims(string accessToken)
    {
        var handler = new JwtSecurityTokenHandler();
        var jwt = handler.ReadJwtToken(accessToken);

        var realmAccess = jwt.Claims.FirstOrDefault(c => c.Type == "realm_access")?.Value;
        var isOrgAdmin = false;
        if (realmAccess is not null)
        {
            try
            {
                var ra = System.Text.Json.JsonDocument.Parse(realmAccess);
                if (ra.RootElement.TryGetProperty("roles", out var roles))
                {
                    isOrgAdmin = roles.EnumerateArray().Any(r => r.GetString() == "org-admin");
                }
            }
            catch { /* ignore parse errors */ }
        }

        return new
        {
            sub = jwt.Subject,
            name = jwt.Claims.FirstOrDefault(c => c.Type == "name")?.Value
                ?? jwt.Claims.FirstOrDefault(c => c.Type == "preferred_username")?.Value,
            email = jwt.Claims.FirstOrDefault(c => c.Type == "email")?.Value,
            isOrgAdmin,
        };
    }

    private string? ReadSessionCookie()
    {
        if (Request.Cookies.TryGetValue(_session.CookieName, out var value) && !string.IsNullOrEmpty(value))
        {
            if (value.StartsWith("chunks-") && int.TryParse(value["chunks-".Length..], out var chunkCount))
            {
                var chunks = new string[chunkCount];
                for (var i = 1; i <= chunkCount; i++)
                {
                    if (Request.Cookies.TryGetValue($"{_session.CookieName}C{i}", out var chunk) && !string.IsNullOrEmpty(chunk))
                    {
                        chunks[i - 1] = chunk;
                    }
                    else
                    {
                        return null;
                    }
                }
                return string.Concat(chunks);
            }
            return value;
        }
        return null;
    }

    private void WriteSessionCookie(string protectedPayload)
    {
        var cookieOptions = new CookieOptions
        {
            HttpOnly = true,
            Secure = _session.SecureCookie,
            SameSite = SameSiteMode.Strict,
            Path = "/api",
            Domain = _session.CookieDomain,
            IsEssential = true,
            MaxAge = TimeSpan.FromHours(_session.MaxSessionHours),
        };

        const int maxCookieSize = 4050;

        if (protectedPayload.Length <= maxCookieSize)
        {
            ClearChunkedCookies();
            Response.Cookies.Append(_session.CookieName, protectedPayload, cookieOptions);
        }
        else
        {
            var chunks = ChunkString(protectedPayload, maxCookieSize);
            Response.Cookies.Append(_session.CookieName, $"chunks-{chunks.Count}", cookieOptions);
            for (var i = 0; i < chunks.Count; i++)
            {
                Response.Cookies.Append($"{_session.CookieName}C{i + 1}", chunks[i], cookieOptions);
            }
        }
    }

    private void ClearSessionCookie()
    {
        var cookieOptions = new CookieOptions
        {
            HttpOnly = true,
            Secure = _session.SecureCookie,
            SameSite = SameSiteMode.Strict,
            Path = "/api",
            Domain = _session.CookieDomain,
        };
        Response.Cookies.Delete(_session.CookieName, cookieOptions);
        ClearChunkedCookies();
    }

    private void ClearChunkedCookies()
    {
        var cookieOptions = new CookieOptions
        {
            HttpOnly = true,
            Secure = _session.SecureCookie,
            SameSite = SameSiteMode.Strict,
            Path = "/api",
            Domain = _session.CookieDomain,
        };
        for (var i = 1; i <= 10; i++)
        {
            Response.Cookies.Delete($"{_session.CookieName}C{i}", cookieOptions);
        }
    }

    private static List<string> ChunkString(string str, int chunkSize)
    {
        var chunks = new List<string>();
        for (var i = 0; i < str.Length; i += chunkSize)
        {
            chunks.Add(str.Substring(i, Math.Min(chunkSize, str.Length - i)));
        }
        return chunks;
    }
}
