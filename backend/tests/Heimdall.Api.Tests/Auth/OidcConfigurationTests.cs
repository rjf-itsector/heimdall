using FluentAssertions;
using Heimdall.Api.Extensions;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace Heimdall.Api.Tests.Auth;

public class OidcConfigurationTests
{
    [Fact]
    public void Build_WithValidOidcConfig_DoesNotThrow()
    {
        var config = new Dictionary<string, string?>
        {
            ["Oidc:Authority"] = "https://example.auth0.com/",
            ["Oidc:ClientId"] = "test-client-id",
            ["Oidc:ClientSecret"] = "test-secret",
            ["ConnectionStrings:DefaultConnection"] = "Host=localhost;Database=test;"
        };

        var builder = WebApplication.CreateBuilder([]);
        builder.Configuration.AddInMemoryCollection(config);

        Action act = () => builder.Services.AddHeimdallAuthentication(builder.Configuration, builder.Environment);
        act.Should().NotThrow();
    }

    [Fact]
    public void AddHeimdallAuthentication_WithMissingAuthority_ThrowsInvalidOperationException()
    {
        var config = new Dictionary<string, string?>
        {
            ["Oidc:ClientId"] = "test-client-id"
        };
        var builder = WebApplication.CreateBuilder([]);
        builder.Configuration.AddInMemoryCollection(config);

        Action act = () => builder.Services.AddHeimdallAuthentication(builder.Configuration, builder.Environment);
        act.Should().Throw<InvalidOperationException>().WithMessage("*OIDC*Authority*");
    }

    [Fact]
    public void AddHeimdallAuthentication_WithMissingClientId_ThrowsInvalidOperationException()
    {
        var config = new Dictionary<string, string?>
        {
            ["Oidc:Authority"] = "https://example.auth0.com/"
        };
        var builder = WebApplication.CreateBuilder([]);
        builder.Configuration.AddInMemoryCollection(config);

        Action act = () => builder.Services.AddHeimdallAuthentication(builder.Configuration, builder.Environment);
        act.Should().Throw<InvalidOperationException>().WithMessage("*OIDC*ClientId*");
    }
}
