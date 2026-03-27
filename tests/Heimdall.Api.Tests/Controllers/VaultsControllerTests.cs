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

public class VaultsControllerTests : IClassFixture<WebApplicationFactory<Program>>, IAsyncLifetime
{
    private readonly Guid _testUserId = Guid.NewGuid();
    private readonly Guid _testOrgId = Guid.NewGuid();
    private readonly WebApplicationFactory<Program> _factory;
    private readonly string _dbName = "VaultsTestDb-" + Guid.NewGuid();

    public VaultsControllerTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Oidc:Authority", "https://test.auth.example.com/");
            builder.UseSetting("Oidc:ClientId", "test-client");
            builder.UseSetting("Oidc:ClientSecret", "test-secret");
            builder.UseSetting("ConnectionStrings:DefaultConnection", "Host=localhost;Database=test;");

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

    private async Task SeedUserPublicKeyAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HeimdallDbContext>();
        db.UserPublicKeys.Add(new UserPublicKey(_testUserId, "test-pem", "RSA-4096-OAEP"));
        await db.SaveChangesAsync();
    }

    private async Task<Guid> SeedVaultWithMemberAsync(Guid? memberId = null, VaultRole role = VaultRole.Owner)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HeimdallDbContext>();
        var vault = new Vault(_testOrgId, "Seeded Vault " + Guid.NewGuid(), _testUserId);
        db.Vaults.Add(vault);
        var actualMemberId = memberId ?? _testUserId;
        db.VaultMembers.Add(new VaultMember(vault.Id, actualMemberId, role, "wvek", _testUserId));
        await db.SaveChangesAsync();
        return vault.Id;
    }

    [Fact]
    public async Task PostVault_WithValidRequest_Returns201WithVaultDto()
    {
        await SeedUserPublicKeyAsync();
        var client = CreateAuthenticatedClient();

        var body = new
        {
            name = "New Vault",
            description = "Test",
            wrappedVekForServer = "server-wvek",
            membersWvek = new[] { new { userId = _testUserId, wrappedVek = "creator-wvek" } }
        };

        var response = await client.PostAsJsonAsync("/api/vaults", body);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var vault = await response.Content.ReadFromJsonAsync<VaultDto>();
        vault.Should().NotBeNull();
        vault!.Name.Should().Be("New Vault");
        vault.Members.Should().ContainSingle(m => m.UserId == _testUserId && m.Role == VaultRole.Owner);
    }

    [Fact]
    public async Task PostVault_WithMissingName_Returns400()
    {
        var client = CreateAuthenticatedClient();
        var body = new
        {
            name = "",
            wrappedVekForServer = "server-wvek",
            membersWvek = new[] { new { userId = _testUserId, wrappedVek = "creator-wvek" } }
        };

        var response = await client.PostAsJsonAsync("/api/vaults", body);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task PostVault_WithoutAuthentication_Returns401()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var body = new
        {
            name = "Vault",
            wrappedVekForServer = "server-wvek",
            membersWvek = new[] { new { userId = _testUserId, wrappedVek = "creator-wvek" } }
        };

        var response = await client.PostAsJsonAsync("/api/vaults", body);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetVaults_ReturnsListOfUserVaults()
    {
        var vaultId = await SeedVaultWithMemberAsync(_testUserId, VaultRole.Owner);
        var client = CreateAuthenticatedClient();

        var response = await client.GetAsync("/api/vaults");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var vaults = await response.Content.ReadFromJsonAsync<List<VaultDto>>();
        vaults.Should().NotBeNull();
        vaults!.Should().Contain(v => v.Id == vaultId);
    }

    [Fact]
    public async Task GetVaultById_WithValidId_Returns200()
    {
        var vaultId = await SeedVaultWithMemberAsync(_testUserId, VaultRole.Owner);
        var client = CreateAuthenticatedClient();

        var response = await client.GetAsync($"/api/vaults/{vaultId}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var vault = await response.Content.ReadFromJsonAsync<VaultDto>();
        vault.Should().NotBeNull();
        vault!.Id.Should().Be(vaultId);
    }

    [Fact]
    public async Task GetVaultById_NonExistentId_Returns404()
    {
        var client = CreateAuthenticatedClient();
        var response = await client.GetAsync($"/api/vaults/{Guid.NewGuid()}");
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetVaultById_NonMember_Returns403()
    {
        var otherUserId = Guid.NewGuid();
        var vaultId = await SeedVaultWithMemberAsync(otherUserId, VaultRole.Owner);
        var client = CreateAuthenticatedClient(); // logged in as _testUserId, who is NOT a member

        var response = await client.GetAsync($"/api/vaults/{vaultId}");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
