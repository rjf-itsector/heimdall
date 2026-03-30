using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;

namespace Heimdall.Api.Authentication;

public sealed class SessionCookieMiddleware
{
    private readonly RequestDelegate _next;
    private readonly SessionCookieOptions _options;
    private readonly ILogger<SessionCookieMiddleware> _logger;

    public SessionCookieMiddleware(
        RequestDelegate next,
        IOptions<SessionCookieOptions> options,
        ILogger<SessionCookieMiddleware> logger)
    {
        _next = next;
        _options = options.Value;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, SessionProtector protector, IHttpClientFactory httpClientFactory)
    {
        // Skip if request already has an Authorization header (e.g., API key auth, CLI)
        if (context.Request.Headers.ContainsKey(HeaderNames.Authorization))
        {
            await _next(context);
            return;
        }

        // Skip auth endpoints themselves to avoid circular processing
        var path = context.Request.Path.Value;
        if (path != null && path.StartsWith("/api/auth/", StringComparison.OrdinalIgnoreCase))
        {
            await _next(context);
            return;
        }

        var cookieValue = ReadSessionCookie(context.Request.Cookies);
        if (cookieValue is null)
        {
            await _next(context);
            return;
        }

        var payload = protector.Unprotect(cookieValue);
        if (payload is null)
        {
            _logger.LogWarning("Failed to decrypt session cookie — clearing it");
            ClearSessionCookie(context.Response.Cookies);
            await _next(context);
            return;
        }

        // Check absolute session maximum
        var maxLifetime = TimeSpan.FromHours(_options.MaxSessionHours);
        if (DateTimeOffset.UtcNow - payload.SessionStart > maxLifetime)
        {
            _logger.LogInformation("Session exceeded max lifetime — clearing cookie");
            ClearSessionCookie(context.Response.Cookies);
            await _next(context);
            return;
        }

        // Check idle timeout
        var idleTimeout = TimeSpan.FromMinutes(_options.IdleTimeoutMinutes);
        if (DateTimeOffset.UtcNow - payload.LastActivity > idleTimeout)
        {
            _logger.LogInformation("Session idle timeout exceeded — clearing cookie");
            ClearSessionCookie(context.Response.Cookies);
            await _next(context);
            return;
        }

        // If access token is expired, attempt refresh
        if (payload.AccessTokenExpiry <= DateTimeOffset.UtcNow.AddSeconds(30))
        {
            var refreshed = await TryRefreshTokenAsync(payload, httpClientFactory, context.RequestServices);
            if (refreshed is null)
            {
                _logger.LogInformation("Token refresh failed — clearing session");
                ClearSessionCookie(context.Response.Cookies);
                await _next(context);
                return;
            }

            payload = refreshed;
        }

        // Update last activity and rewrite cookie (sliding window)
        payload.LastActivity = DateTimeOffset.UtcNow;
        WriteSessionCookie(context.Response.Cookies, protector.Protect(payload));

        // Inject Bearer token into the request for downstream JWT validation
        context.Request.Headers[HeaderNames.Authorization] = $"Bearer {payload.AccessToken}";

        await _next(context);
    }

    private string? ReadSessionCookie(IRequestCookieCollection cookies)
    {
        // Support chunked cookies (ASP.NET Core ChunkingCookieManager pattern)
        // First try to read a single cookie
        if (cookies.TryGetValue(_options.CookieName, out var value) && !string.IsNullOrEmpty(value))
        {
            // Check if this is a chunks indicator
            if (value.StartsWith("chunks-"))
            {
                if (int.TryParse(value["chunks-".Length..], out var chunkCount))
                {
                    return ReadChunkedCookie(cookies, chunkCount);
                }
                return null;
            }
            return value;
        }
        return null;
    }

    private string? ReadChunkedCookie(IRequestCookieCollection cookies, int chunkCount)
    {
        var chunks = new string[chunkCount];
        for (var i = 1; i <= chunkCount; i++)
        {
            if (cookies.TryGetValue($"{_options.CookieName}C{i}", out var chunk) && !string.IsNullOrEmpty(chunk))
            {
                chunks[i - 1] = chunk;
            }
            else
            {
                return null; // Missing chunk — corrupt
            }
        }
        return string.Concat(chunks);
    }

    internal void WriteSessionCookie(IResponseCookies cookies, string protectedPayload)
    {
        var cookieOptions = new CookieOptions
        {
            HttpOnly = true,
            Secure = _options.SecureCookie,
            SameSite = Microsoft.AspNetCore.Http.SameSiteMode.Strict,
            Path = "/api",
            Domain = _options.CookieDomain,
            IsEssential = true,
            MaxAge = TimeSpan.FromHours(_options.MaxSessionHours),
        };

        const int maxCookieSize = 4050; // Slightly under 4096 to account for name/metadata

        if (protectedPayload.Length <= maxCookieSize)
        {
            // Clear any previous chunks
            ClearChunkedCookies(cookies);
            cookies.Append(_options.CookieName, protectedPayload, cookieOptions);
        }
        else
        {
            // Write chunked cookies
            var chunks = ChunkString(protectedPayload, maxCookieSize);
            cookies.Append(_options.CookieName, $"chunks-{chunks.Count}", cookieOptions);
            for (var i = 0; i < chunks.Count; i++)
            {
                cookies.Append($"{_options.CookieName}C{i + 1}", chunks[i], cookieOptions);
            }
        }
    }

    internal void ClearSessionCookie(IResponseCookies cookies)
    {
        var cookieOptions = new CookieOptions
        {
            HttpOnly = true,
            Secure = _options.SecureCookie,
            SameSite = Microsoft.AspNetCore.Http.SameSiteMode.Strict,
            Path = "/api",
            Domain = _options.CookieDomain,
        };

        cookies.Delete(_options.CookieName, cookieOptions);
        ClearChunkedCookies(cookies);
    }

    private void ClearChunkedCookies(IResponseCookies cookies)
    {
        var cookieOptions = new CookieOptions
        {
            HttpOnly = true,
            Secure = _options.SecureCookie,
            SameSite = Microsoft.AspNetCore.Http.SameSiteMode.Strict,
            Path = "/api",
            Domain = _options.CookieDomain,
        };

        // Clear up to 10 potential chunks (Keycloak JWTs shouldn't exceed this)
        for (var i = 1; i <= 10; i++)
        {
            cookies.Delete($"{_options.CookieName}C{i}", cookieOptions);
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

    private async Task<SessionPayload?> TryRefreshTokenAsync(
        SessionPayload payload,
        IHttpClientFactory httpClientFactory,
        IServiceProvider services)
    {
        try
        {
            var oidcSettings = services.GetRequiredService<IOptions<OidcSettings>>().Value;
            var client = httpClientFactory.CreateClient("keycloak");

            var tokenEndpoint = $"{oidcSettings.Authority}/protocol/openid-connect/token";

            var requestBody = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "refresh_token",
                ["client_id"] = "heimdall-frontend",
                ["refresh_token"] = payload.RefreshToken,
            });

            var response = await client.PostAsync(tokenEndpoint, requestBody);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Keycloak token refresh returned {StatusCode}", response.StatusCode);
                return null;
            }

            var tokenData = await response.Content.ReadFromJsonAsync<KeycloakTokenResponse>();
            if (tokenData is null || string.IsNullOrEmpty(tokenData.access_token))
            {
                return null;
            }

            return new SessionPayload
            {
                AccessToken = tokenData.access_token,
                RefreshToken = tokenData.refresh_token ?? payload.RefreshToken,
                IdToken = tokenData.id_token ?? payload.IdToken,
                AccessTokenExpiry = DateTimeOffset.UtcNow.AddSeconds(tokenData.expires_in),
                SessionStart = payload.SessionStart,
                LastActivity = DateTimeOffset.UtcNow,
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Token refresh failed with exception");
            return null;
        }
    }

    internal sealed record KeycloakTokenResponse(
        string access_token,
        string? refresh_token,
        string? id_token,
        int expires_in,
        string? token_type);
}
