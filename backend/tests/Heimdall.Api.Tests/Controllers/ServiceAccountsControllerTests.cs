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

public class ServiceAccountsControllerTests : IClassFixture<WebApplicationFactory<Program>>, IAsyncLifetime
{
    private readonly Guid _testUserId = Guid.NewGuid();
    private readonly Guid _testOrgId = Guid.NewGuid();
    private readonly WebApplicationFactory<Program> _factory;
    private readonly string _dbName = "SaTestDb-" + Guid.NewGuid();

    public ServiceAccountsControllerTests(WebApplicationFactory<Program> factory)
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

    private async Task<Guid> SeedVaultWithMemberAsync(Guid? userId = null, VaultRole role = VaultRole.Owner)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HeimdallDbContext>();
        var vault = new Vault(_testOrgId, "Test Vault " + Guid.NewGuid(), _testUserId);
        db.Vaults.Add(vault);
        var memberId = userId ?? _testUserId;
        db.VaultMembers.Add(new VaultMember(vault.Id, memberId, role, "wvek", _testUserId));
        await db.SaveChangesAsync();
        return vault.Id;
    }

    private async Task<ServiceAccount> SeedServiceAccountAsync(Guid vaultId)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HeimdallDbContext>();
        var sa = new ServiceAccount(vaultId, "Seeded Bot", ServiceAccountType.ReadOnly,
            Guid.NewGuid().ToString("N"), null);
        sa.SetHashedSecret("somehash");
        db.ServiceAccounts.Add(sa);
        await db.SaveChangesAsync();
        return sa;
    }

    [Fact]
    public async Task Post_WithOwnerRole_Returns201WithApiKey()
    {
        var vaultId = await SeedVaultWithMemberAsync(role: VaultRole.Owner);
        var client = CreateAuthenticatedClient();

        var body = new { name = "CI Bot", description = "for CI", type = 1 };
        var response = await client.PostAsJsonAsync($"/api/vaults/{vaultId}/service-accounts", body);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var dto = await response.Content.ReadFromJsonAsync<ServiceAccountCreatedDto>();
        dto.Should().NotBeNull();
        dto!.ApiKey.Should().StartWith("hsa_");
        dto.Name.Should().Be("CI Bot");
        dto.IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task Post_WithManagerRole_Returns201()
    {
        var vaultId = await SeedVaultWithMemberAsync(role: VaultRole.Manager);
        var client = CreateAuthenticatedClient();

        var body = new { name = "Deploy Bot", type = 2 };
        var response = await client.PostAsJsonAsync($"/api/vaults/{vaultId}/service-accounts", body);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Post_WithReaderRole_Returns403()
    {
        var vaultId = await SeedVaultWithMemberAsync(role: VaultRole.Reader);
        var client = CreateAuthenticatedClient();

        var body = new { name = "Bot", type = 1 };
        var response = await client.PostAsJsonAsync($"/api/vaults/{vaultId}/service-accounts", body);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Post_WithoutAuth_Returns401()
    {
        var vaultId = await SeedVaultWithMemberAsync();
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var body = new { name = "Bot", type = 1 };
        var response = await client.PostAsJsonAsync($"/api/vaults/{vaultId}/service-accounts", body);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Get_WithOwnerRole_ReturnsServiceAccountList()
    {
        var vaultId = await SeedVaultWithMemberAsync(role: VaultRole.Owner);
        await SeedServiceAccountAsync(vaultId);
        var client = CreateAuthenticatedClient();

        var response = await client.GetAsync($"/api/vaults/{vaultId}/service-accounts");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var list = await response.Content.ReadFromJsonAsync<List<ServiceAccountDto>>();
        list.Should().HaveCountGreaterThan(0);
    }

    [Fact]
    public async Task Delete_WithOwnerRole_Returns204AndRevokes()
    {
        var vaultId = await SeedVaultWithMemberAsync(role: VaultRole.Owner);
        var sa = await SeedServiceAccountAsync(vaultId);
        var client = CreateAuthenticatedClient();

        var response = await client.DeleteAsync($"/api/vaults/{vaultId}/service-accounts/{sa.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HeimdallDbContext>();
        var updated = await db.ServiceAccounts.FindAsync(sa.Id);
        updated!.IsActive.Should().BeFalse();
    }
}
