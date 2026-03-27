using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Heimdall.Api.Tests.Helpers;
using Heimdall.Application.DTOs;
using Heimdall.Domain.Entities;
using Heimdall.Domain.Enums;
using Heimdall.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Heimdall.Api.Tests.Controllers;

public class AuditLogControllerTests : IClassFixture<WebApplicationFactory<Program>>, IAsyncLifetime
{
    private readonly Guid _testUserId = Guid.NewGuid();
    private readonly Guid _testOrgId = Guid.NewGuid();
    private readonly WebApplicationFactory<Program> _factory;
    private readonly string _dbName = "AuditLogTestDb-" + Guid.NewGuid();

    // Use a known 32-byte base64 HMAC key for tests
    private static readonly string TestHmacKey =
        Convert.ToBase64String(Enumerable.Range(0, 32).Select(i => (byte)i).ToArray());

    public AuditLogControllerTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Oidc:Authority", "https://test.auth.example.com/");
            builder.UseSetting("Oidc:ClientId", "test-client");
            builder.UseSetting("Oidc:ClientSecret", "test-secret");
            builder.UseSetting("ConnectionStrings:DefaultConnection", "Host=localhost;Database=test;");
            builder.UseSetting("AuditLog:HmacKey", TestHmacKey);

            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll(typeof(IDbContextOptionsConfiguration<HeimdallDbContext>));
                services.AddDbContext<HeimdallDbContext>(options =>
                    options.UseInMemoryDatabase(_dbName));

                services
                    .AddAuthentication(TestAuthHandler.SchemeName)
                    .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(
                        TestAuthHandler.SchemeName, _ => { });
            });
        });
    }

    public Task InitializeAsync() => Task.CompletedTask;
    public Task DisposeAsync() => Task.CompletedTask;

    private HttpClient CreateAuthenticatedClient()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        client.DefaultRequestHeaders.Add("X-Test-Auth", "true");
        client.DefaultRequestHeaders.Add("X-Test-UserId", _testUserId.ToString());
        client.DefaultRequestHeaders.Add("X-Test-OrgId", _testOrgId.ToString());
        return client;
    }

    private async Task<Guid> SeedVaultWithOwnerAsync(VaultRole role = VaultRole.Owner)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HeimdallDbContext>();
        var vault = new Vault(_testOrgId, "Audit Vault " + Guid.NewGuid(), _testUserId);
        db.Vaults.Add(vault);
        db.VaultMembers.Add(new VaultMember(vault.Id, _testUserId, role, "wvek", _testUserId));
        await db.SaveChangesAsync();
        return vault.Id;
    }

    private async Task SeedUserAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HeimdallDbContext>();
        var user = new User(_testOrgId, "admin@example.com", "Admin User", $"sub|{_testUserId}");
        db.Users.Add(user);
        // Force the Id so the handler can look up by _testUserId
        db.Entry(user).Property("Id").CurrentValue = _testUserId;
        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task GetVaultAudit_AsOwner_Returns200()
    {
        var vaultId = await SeedVaultWithOwnerAsync(VaultRole.Owner);
        var client = CreateAuthenticatedClient();

        var response = await client.GetAsync($"/api/vaults/{vaultId}/audit");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<PagedResult<AuditLogEntryDto>>();
        result.Should().NotBeNull();
        result!.Items.Should().NotBeNull();
    }

    [Fact]
    public async Task GetVaultAudit_AsReader_Returns403()
    {
        var vaultId = await SeedVaultWithOwnerAsync(VaultRole.Reader);
        var client = CreateAuthenticatedClient();

        var response = await client.GetAsync($"/api/vaults/{vaultId}/audit");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task GetVaultAudit_NotAuthenticated_Returns401()
    {
        var vaultId = await SeedVaultWithOwnerAsync();
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var response = await client.GetAsync($"/api/vaults/{vaultId}/audit");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetVaultAudit_WithEventTypeFilter_Returns200()
    {
        var vaultId = await SeedVaultWithOwnerAsync(VaultRole.Owner);
        var client = CreateAuthenticatedClient();

        var response = await client.GetAsync($"/api/vaults/{vaultId}/audit?eventType=secret.created");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<PagedResult<AuditLogEntryDto>>();
        result.Should().NotBeNull();
    }

    [Fact]
    public async Task GetVaultAudit_WithTakeParameter_RespectsMaxLimit()
    {
        var vaultId = await SeedVaultWithOwnerAsync(VaultRole.Owner);
        var client = CreateAuthenticatedClient();

        var response = await client.GetAsync($"/api/vaults/{vaultId}/audit?take=5");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<PagedResult<AuditLogEntryDto>>();
        result!.Take.Should().Be(5);
    }

    [Fact]
    public async Task GetVaultAudit_TakeExceeds100_ClampsTo100()
    {
        var vaultId = await SeedVaultWithOwnerAsync(VaultRole.Owner);
        var client = CreateAuthenticatedClient();

        var response = await client.GetAsync($"/api/vaults/{vaultId}/audit?take=500");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<PagedResult<AuditLogEntryDto>>();
        result!.Take.Should().Be(100);
    }

    [Fact]
    public async Task GetVaultAuditVerify_EmptyChain_ReturnsIsValidTrue()
    {
        var vaultId = await SeedVaultWithOwnerAsync(VaultRole.Owner);
        var client = CreateAuthenticatedClient();

        var response = await client.GetAsync($"/api/vaults/{vaultId}/audit/verify");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<VerifyResponse>();
        result!.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task GetOrganisationAudit_SameOrg_Returns200()
    {
        await SeedUserAsync();
        var client = CreateAuthenticatedClient();

        var response = await client.GetAsync($"/api/organisations/{_testOrgId}/audit");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task GetOrganisationAudit_DifferentOrg_Returns403()
    {
        var differentOrgId = Guid.NewGuid();
        // Seed a user whose org is _testOrgId, but query a different org
        await SeedUserAsync();
        var client = CreateAuthenticatedClient();

        var response = await client.GetAsync($"/api/organisations/{differentOrgId}/audit");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task GetOrganisationAudit_NotAuthenticated_Returns401()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var response = await client.GetAsync($"/api/organisations/{_testOrgId}/audit");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private sealed record VerifyResponse(bool IsValid);
}
