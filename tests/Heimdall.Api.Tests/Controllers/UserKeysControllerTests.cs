using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Heimdall.Api.Tests.Helpers;
using Heimdall.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Heimdall.Api.Tests.Controllers;

public class UserKeysControllerTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly Guid _testUserId = Guid.NewGuid();
    private readonly Guid _testOrgId = Guid.NewGuid();
    private readonly WebApplicationFactory<Program> _factory;

    public UserKeysControllerTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Oidc:Authority", "https://test.auth.example.com/");
            builder.UseSetting("Oidc:ClientId", "test-client");
            builder.UseSetting("Oidc:ClientSecret", "test-secret");
            builder.UseSetting("ConnectionStrings:DefaultConnection",
                "Host=localhost;Database=test;");

            builder.ConfigureTestServices(services =>
            {
                // EF Core 8+: options are stored as IDbContextOptionsConfiguration<T>, not DbContextOptions<T>
                services.RemoveAll(typeof(IDbContextOptionsConfiguration<HeimdallDbContext>));
                services.AddDbContext<HeimdallDbContext>(options =>
                    options.UseInMemoryDatabase("UserKeysTestDb-" + Guid.NewGuid()));

                services
                    .AddAuthentication(TestAuthHandler.SchemeName)
                    .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(
                        TestAuthHandler.SchemeName, _ => { });
            });
        });
    }

    private HttpClient CreateAuthenticatedClient()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        client.DefaultRequestHeaders.Add("X-Test-Auth", "true");
        client.DefaultRequestHeaders.Add("X-Test-UserId", _testUserId.ToString());
        client.DefaultRequestHeaders.Add("X-Test-OrgId", _testOrgId.ToString());
        return client;
    }

    [Fact]
    public async Task PostKey_WithValidSpki_Returns201WithKeyId()
    {
        var client = CreateAuthenticatedClient();
        var body = new { keySpki = "dGVzdC1zcGtpLWJhc2U2NA==", algorithm = "RSA-4096-OAEP" };

        var response = await client.PostAsJsonAsync("/api/users/me/keys", body);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var result = await response.Content.ReadFromJsonAsync<KeyIdResponse>();
        result.Should().NotBeNull();
        result!.KeyId.Should().NotBeEmpty();
    }

    [Fact]
    public async Task PostKey_WithEmptySpki_Returns400()
    {
        var client = CreateAuthenticatedClient();
        var body = new { keySpki = "", algorithm = "RSA-4096-OAEP" };

        var response = await client.PostAsJsonAsync("/api/users/me/keys", body);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task PostKey_WithoutAuthentication_Returns401()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        // No X-Test-Auth header → TestAuthHandler returns NoResult → 401

        var body = new { keySpki = "dGVzdA==", algorithm = "RSA-4096-OAEP" };
        var response = await client.PostAsJsonAsync("/api/users/me/keys", body);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private sealed record KeyIdResponse(Guid KeyId);
}
