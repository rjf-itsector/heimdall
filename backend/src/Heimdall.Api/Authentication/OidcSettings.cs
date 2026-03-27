namespace Heimdall.Api.Authentication;

public class OidcSettings
{
    public const string SectionName = "Oidc";
    public string Authority { get; set; } = string.Empty;
    public string ClientId { get; set; } = string.Empty;
    public string ClientSecret { get; set; } = string.Empty;
    public string[] Scopes { get; set; } = ["openid", "profile", "email"];
    public string? MetadataAddress { get; set; }
    public string? ValidIssuer { get; set; }
}
