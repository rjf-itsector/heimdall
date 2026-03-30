namespace Heimdall.Api.Authentication;

public sealed class SessionCookieOptions
{
    public const string SectionName = "Session";

    public string CookieName { get; set; } = "heimdall_session";
    public int IdleTimeoutMinutes { get; set; } = 30;
    public int MaxSessionHours { get; set; } = 8;
    public string? CookieDomain { get; set; }
    public bool SecureCookie { get; set; } = true;
}
