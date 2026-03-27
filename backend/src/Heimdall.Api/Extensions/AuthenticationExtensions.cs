using Heimdall.Api.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;

namespace Heimdall.Api.Extensions;

public static class AuthenticationExtensions
{
    public static IServiceCollection AddHeimdallAuthentication(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        var settings = configuration.GetSection(OidcSettings.SectionName).Get<OidcSettings>()
            ?? new OidcSettings();

        if (string.IsNullOrWhiteSpace(settings.Authority))
            throw new InvalidOperationException(
                "OIDC Authority is required. Set Oidc:Authority in configuration.");

        if (string.IsNullOrWhiteSpace(settings.ClientId))
            throw new InvalidOperationException(
                "OIDC ClientId is required. Set Oidc:ClientId in configuration.");

        services.Configure<OidcSettings>(configuration.GetSection(OidcSettings.SectionName));

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.Authority = settings.Authority;
                options.Audience = settings.ClientId;
                options.RequireHttpsMetadata = !environment.IsDevelopment();

                if (!string.IsNullOrWhiteSpace(settings.MetadataAddress))
                    options.MetadataAddress = settings.MetadataAddress;

                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromSeconds(30),
                    ValidIssuer = !string.IsNullOrWhiteSpace(settings.ValidIssuer)
                        ? settings.ValidIssuer
                        : null
                };
            })
            .AddScheme<Microsoft.AspNetCore.Authentication.AuthenticationSchemeOptions, ApiKeyAuthenticationHandler>(
                ApiKeyAuthenticationHandler.SchemeName, _ => { });

        services.AddAuthorization(opts =>
        {
            opts.AddPolicy("ApiKeyPolicy", policy =>
                policy.AddAuthenticationSchemes(ApiKeyAuthenticationHandler.SchemeName)
                      .RequireAuthenticatedUser());

            opts.AddPolicy("OrgAdmin", policy =>
                policy.RequireAuthenticatedUser()
                      .RequireClaim("isOrgAdmin", "true"));
        });

        return services;
    }
}
