using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Heimdall.Application.DTOs;
using Heimdall.Application.Services;
using Heimdall.Domain.Entities;
using Heimdall.Domain.Enums;
using Heimdall.Infrastructure.Persistence;
using Heimdall.Infrastructure.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Heimdall.Api.Tests.Integration;

public class ServiceAccountAuthTests : IClassFixture<WebApplicationFactory<Program>>, IAsyncLifetime
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly string _dbName = "SaAuthTestDb-" + Guid.NewGuid();
    private readonly IApiKeyService _apiKeyService = new ApiKeyService();

    public ServiceAccountAuthTests(WebApplicationFactory<Program> factory)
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
            });
        });
    }

    public Task InitializeAsync() => Task.CompletedTask;
    public Task DisposeAsync() => Task.CompletedTask;

    private HttpClient CreateUnauthenticatedClient()
        => _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    private async Task<(Guid vaultId, string rawApiKey)> SeedVaultWithServiceAccountAsync(
        ServiceAccountType type = ServiceAccountType.ReadOnly)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HeimdallDbContext>();

        var orgId = Guid.NewGuid();
        var vault = new Vault(orgId, "Integration Vault " + Guid.NewGuid(), Guid.NewGuid());
        db.Vaults.Add(vault);

        var rawKey = _apiKeyService.GenerateApiKey();
        var hash = _apiKeyService.HashApiKey(rawKey);

        var sa = new ServiceAccount(vault.Id, "Test SA", type, Guid.NewGuid().ToString("N"));
        sa.SetHashedSecret(hash);
        db.ServiceAccounts.Add(sa);

        await db.SaveChangesAsync();
        return (vault.Id, rawKey);
    }

    private async Task<(Guid vaultId, Guid otherVaultId, string rawApiKey)> SeedTwoVaultsWithOneServiceAccountAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HeimdallDbContext>();

        var orgId = Guid.NewGuid();
        var vault1 = new Vault(orgId, "Vault 1 " + Guid.NewGuid(), Guid.NewGuid());
        var vault2 = new Vault(orgId, "Vault 2 " + Guid.NewGuid(), Guid.NewGuid());
        db.Vaults.AddRange(vault1, vault2);

        var rawKey = _apiKeyService.GenerateApiKey();
        var hash = _apiKeyService.HashApiKey(rawKey);

        var sa = new ServiceAccount(vault1.Id, "SA for Vault1", ServiceAccountType.ReadOnly,
            Guid.NewGuid().ToString("N"));
        sa.SetHashedSecret(hash);
        db.ServiceAccounts.Add(sa);

        await db.SaveChangesAsync();
        return (vault1.Id, vault2.Id, rawKey);
    }

    [Fact]
    public async Task GetSecrets_WithValidApiKey_Returns200()
    {
        var (vaultId, rawKey) = await SeedVaultWithServiceAccountAsync();
        var client = CreateUnauthenticatedClient();
        client.DefaultRequestHeaders.Add("Authorization", $"ApiKey {rawKey}");

        var response = await client.GetAsync($"/api/integration/vaults/{vaultId}/secrets");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task GetSecrets_WithInvalidApiKey_Returns401()
    {
        var (vaultId, _) = await SeedVaultWithServiceAccountAsync();
        var client = CreateUnauthenticatedClient();
        client.DefaultRequestHeaders.Add("Authorization", "ApiKey hsa_invalidkey");

        var response = await client.GetAsync($"/api/integration/vaults/{vaultId}/secrets");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetSecrets_WithValidKeyForDifferentVault_Returns403()
    {
        var (_, otherVaultId, rawKey) = await SeedTwoVaultsWithOneServiceAccountAsync();
        var client = CreateUnauthenticatedClient();
        client.DefaultRequestHeaders.Add("Authorization", $"ApiKey {rawKey}");

        var response = await client.GetAsync($"/api/integration/vaults/{otherVaultId}/secrets");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task GetSecrets_WithoutAuthHeader_Returns401()
    {
        var (vaultId, _) = await SeedVaultWithServiceAccountAsync();
        var client = CreateUnauthenticatedClient();

        var response = await client.GetAsync($"/api/integration/vaults/{vaultId}/secrets");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetSecret_WithValidApiKey_Returns200WithSecretData()
    {
        var (vaultId, rawKey) = await SeedVaultWithServiceAccountAsync();

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HeimdallDbContext>();
        var secret = new Secret(vaultId, "db-password", SecretType.KeyValue, Guid.NewGuid());
        db.Secrets.Add(secret);
        await db.SaveChangesAsync();

        var client = CreateUnauthenticatedClient();
        client.DefaultRequestHeaders.Add("Authorization", $"ApiKey {rawKey}");

        var response = await client.GetAsync($"/api/integration/vaults/{vaultId}/secrets/{secret.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var dto = await response.Content.ReadFromJsonAsync<SecretDto>();
        dto!.Name.Should().Be("db-password");
    }
}
