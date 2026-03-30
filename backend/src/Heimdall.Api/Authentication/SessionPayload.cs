namespace Heimdall.Api.Authentication;

public sealed class SessionPayload
{
    public required string AccessToken { get; set; }
    public required string RefreshToken { get; set; }
    public required string IdToken { get; set; }
    public required DateTimeOffset AccessTokenExpiry { get; set; }
    public required DateTimeOffset SessionStart { get; set; }
    public required DateTimeOffset LastActivity { get; set; }
}
