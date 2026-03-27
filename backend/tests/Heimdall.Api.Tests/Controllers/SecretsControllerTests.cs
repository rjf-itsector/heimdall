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

public class SecretsControllerTests : IClassFixture<WebApplicationFactory<Program>>, IAsyncLifetime
{
    private readonly Guid _testUserId = Guid.NewGuid();
    private readonly Guid _testOrgId = Guid.NewGuid();
    private readonly WebApplicationFactory<Program> _factory;
    private readonly string _dbName = "SecretsTestDb-" + Guid.NewGuid();

    public SecretsControllerTests(WebApplicationFactory<Program> factory)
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

    private async Task<Guid> SeedVaultWithMemberAsync(VaultRole role = VaultRole.Owner)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HeimdallDbContext>();
        var vault = new Vault(_testOrgId, "Seeded Vault " + Guid.NewGuid(), _testUserId);
        db.Vaults.Add(vault);
        db.VaultMembers.Add(new VaultMember(vault.Id, _testUserId, role, "wvek", _testUserId));
        await db.SaveChangesAsync();
        return vault.Id;
    }

    private async Task<Guid> SeedSecretWithVersionAsync(Guid vaultId)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HeimdallDbContext>();
        var secret = new Secret(vaultId, "DB_PASSWORD", SecretType.KeyValue, _testUserId);
        db.Secrets.Add(secret);
        db.SecretVersions.Add(new SecretVersion(secret.Id, 1, "cipher==", "iv==", "tag==", _testUserId));
        await db.SaveChangesAsync();
        return secret.Id;
    }

    [Fact]
    public async Task PostSecret_WithValidRequest_Returns201WithSecretDto()
    {
        var vaultId = await SeedVaultWithMemberAsync();
        var client = CreateAuthenticatedClient();

        var body = new
        {
            name = "MY_API_KEY",
            secretType = (int)SecretType.KeyValue,
            ciphertextBase64 = "cipher==",
            ivBase64 = "iv==",
            tagBase64 = "tag=="
        };

        var response = await client.PostAsJsonAsync($"/api/vaults/{vaultId}/secrets", body);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var secret = await response.Content.ReadFromJsonAsync<SecretDto>();
        secret.Should().NotBeNull();
        secret!.Name.Should().Be("MY_API_KEY");
        secret.VaultId.Should().Be(vaultId);
        secret.CiphertextBase64.Should().Be("cipher==");
    }

    [Fact]
    public async Task PostSecret_WithMissingName_Returns400()
    {
        var vaultId = await SeedVaultWithMemberAsync();
        var client = CreateAuthenticatedClient();

        var body = new
        {
            name = "",
            secretType = (int)SecretType.KeyValue,
            ciphertextBase64 = "cipher==",
            ivBase64 = "iv==",
            tagBase64 = "tag=="
        };

        var response = await client.PostAsJsonAsync($"/api/vaults/{vaultId}/secrets", body);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task PostSecret_WithMissingCiphertext_Returns400()
    {
        var vaultId = await SeedVaultWithMemberAsync();
        var client = CreateAuthenticatedClient();

        var body = new
        {
            name = "MY_KEY",
            secretType = (int)SecretType.KeyValue,
            ciphertextBase64 = "",
            ivBase64 = "iv==",
            tagBase64 = "tag=="
        };

        var response = await client.PostAsJsonAsync($"/api/vaults/{vaultId}/secrets", body);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task PostSecret_WithoutAuth_Returns401()
    {
        var vaultId = await SeedVaultWithMemberAsync();
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var body = new
        {
            name = "KEY",
            secretType = (int)SecretType.KeyValue,
            ciphertextBase64 = "c==",
            ivBase64 = "iv==",
            tagBase64 = "tag=="
        };

        var response = await client.PostAsJsonAsync($"/api/vaults/{vaultId}/secrets", body);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetSecrets_ReturnsList()
    {
        var vaultId = await SeedVaultWithMemberAsync();
        await SeedSecretWithVersionAsync(vaultId);
        await SeedSecretWithVersionAsync(vaultId);
        var client = CreateAuthenticatedClient();

        var response = await client.GetAsync($"/api/vaults/{vaultId}/secrets");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var list = await response.Content.ReadFromJsonAsync<List<SecretSummaryDto>>();
        list.Should().HaveCount(2);
    }

    [Fact]
    public async Task GetSecret_ReturnsSecretWithCiphertextFields()
    {
        var vaultId = await SeedVaultWithMemberAsync();
        var secretId = await SeedSecretWithVersionAsync(vaultId);
        var client = CreateAuthenticatedClient();

        var response = await client.GetAsync($"/api/vaults/{vaultId}/secrets/{secretId}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var secret = await response.Content.ReadFromJsonAsync<SecretDto>();
        secret.Should().NotBeNull();
        secret!.CiphertextBase64.Should().Be("cipher==");
        secret.IvBase64.Should().Be("iv==");
    }

    [Fact]
    public async Task GetSecret_NonExistentSecret_Returns404()
    {
        var vaultId = await SeedVaultWithMemberAsync();
        var client = CreateAuthenticatedClient();

        var response = await client.GetAsync($"/api/vaults/{vaultId}/secrets/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetSecret_NonMember_Returns403()
    {
        // Seed vault without adding the test user as a member
        Guid vaultId;
        Guid secretId;
        var ownerId = Guid.NewGuid();
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HeimdallDbContext>();
            var vault = new Vault(_testOrgId, "Owner Vault " + Guid.NewGuid(), ownerId);
            db.Vaults.Add(vault);
            db.VaultMembers.Add(new VaultMember(vault.Id, ownerId, VaultRole.Owner, "wvek", ownerId));
            var secret = new Secret(vault.Id, "SECRET_X", SecretType.KeyValue, ownerId);
            db.Secrets.Add(secret);
            db.SecretVersions.Add(new SecretVersion(secret.Id, 1, "cipher==", "iv==", "tag==", ownerId));
            await db.SaveChangesAsync();
            vaultId = vault.Id;
            secretId = secret.Id;
        }

        var client = CreateAuthenticatedClient(); // test user is NOT a member
        var response = await client.GetAsync($"/api/vaults/{vaultId}/secrets/{secretId}");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task PutSecret_CreatesNewVersion_Returns200()
    {
        var vaultId = await SeedVaultWithMemberAsync();
        var secretId = await SeedSecretWithVersionAsync(vaultId);
        var client = CreateAuthenticatedClient();

        var body = new
        {
            ciphertextBase64 = "new-cipher==",
            ivBase64 = "new-iv==",
            tagBase64 = "new-tag=="
        };

        var response = await client.PutAsJsonAsync($"/api/vaults/{vaultId}/secrets/{secretId}", body);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var updated = await response.Content.ReadFromJsonAsync<SecretDto>();
        updated!.CiphertextBase64.Should().Be("new-cipher==");
    }

    [Fact]
    public async Task DeleteSecret_SoftDeletes_Returns204()
    {
        var vaultId = await SeedVaultWithMemberAsync();
        var secretId = await SeedSecretWithVersionAsync(vaultId);
        var client = CreateAuthenticatedClient();

        var response = await client.DeleteAsync($"/api/vaults/{vaultId}/secrets/{secretId}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Verify the secret is no longer returned in the list
        var listResponse = await client.GetAsync($"/api/vaults/{vaultId}/secrets");
        var list = await listResponse.Content.ReadFromJsonAsync<List<SecretSummaryDto>>();
        list.Should().BeEmpty();
    }

    [Fact]
    public async Task GetSecretVersions_ReturnsVersionHistory()
    {
        var vaultId = await SeedVaultWithMemberAsync();
        Guid secretId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HeimdallDbContext>();
            var secret = new Secret(vaultId, "VERSIONED_SECRET", SecretType.KeyValue, _testUserId);
            db.Secrets.Add(secret);
            db.SecretVersions.Add(new SecretVersion(secret.Id, 1, "c1==", "iv1==", "t1==", _testUserId));
            db.SecretVersions.Add(new SecretVersion(secret.Id, 2, "c2==", "iv2==", "t2==", _testUserId));
            await db.SaveChangesAsync();
            secretId = secret.Id;
        }

        var client = CreateAuthenticatedClient();
        var response = await client.GetAsync($"/api/vaults/{vaultId}/secrets/{secretId}/versions");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var versions = await response.Content.ReadFromJsonAsync<List<SecretVersionDto>>();
        versions.Should().HaveCount(2);
        versions![0].VersionNumber.Should().Be(2); // sorted descending
    }

    [Fact]
    public async Task PostSecret_ReaderRole_Returns403()
    {
        var vaultId = await SeedVaultWithMemberAsync(VaultRole.Reader);
        var client = CreateAuthenticatedClient();

        var body = new
        {
            name = "KEY",
            secretType = (int)SecretType.KeyValue,
            ciphertextBase64 = "c==",
            ivBase64 = "iv==",
            tagBase64 = "tag=="
        };

        var response = await client.PostAsJsonAsync($"/api/vaults/{vaultId}/secrets", body);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task PostSecret_WithMissingIv_Returns400()
    {
        var vaultId = await SeedVaultWithMemberAsync();
        var client = CreateAuthenticatedClient();

        var body = new
        {
            name = "MY_KEY",
            secretType = (int)SecretType.KeyValue,
            ciphertextBase64 = "cipher==",
            ivBase64 = "",
            tagBase64 = "tag=="
        };

        var response = await client.PostAsJsonAsync($"/api/vaults/{vaultId}/secrets", body);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetSecret_DeletedSecret_Returns404()
    {
        var vaultId = await SeedVaultWithMemberAsync();
        Guid secretId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HeimdallDbContext>();
            var secret = new Secret(vaultId, "DELETED_SECRET", SecretType.KeyValue, _testUserId);
            secret.SoftDelete();
            db.Secrets.Add(secret);
            db.SecretVersions.Add(new SecretVersion(secret.Id, 1, "c==", "iv==", "t==", _testUserId));
            await db.SaveChangesAsync();
            secretId = secret.Id;
        }

        var client = CreateAuthenticatedClient();
        var response = await client.GetAsync($"/api/vaults/{vaultId}/secrets/{secretId}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetSecretVersion_ReturnsSpecificVersion()
    {
        var vaultId = await SeedVaultWithMemberAsync();
        Guid secretId;
        Guid version1Id;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HeimdallDbContext>();
            var secret = new Secret(vaultId, "VERSIONED_SECRET_2", SecretType.KeyValue, _testUserId);
            db.Secrets.Add(secret);
            var v1 = new SecretVersion(secret.Id, 1, "c1==", "iv1==", "t1==", _testUserId);
            var v2 = new SecretVersion(secret.Id, 2, "c2==", "iv2==", "t2==", _testUserId);
            db.SecretVersions.Add(v1);
            db.SecretVersions.Add(v2);
            await db.SaveChangesAsync();
            secretId = secret.Id;
            version1Id = v1.Id;
        }

        var client = CreateAuthenticatedClient();
        var response = await client.GetAsync($"/api/vaults/{vaultId}/secrets/{secretId}/versions/{version1Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var version = await response.Content.ReadFromJsonAsync<SecretVersionDto>();
        version.Should().NotBeNull();
        version!.VersionNumber.Should().Be(1);
        version.CiphertextBase64.Should().Be("c1==");
    }

    [Fact]
    public async Task GetSecretVersion_NonExistentVersion_Returns404()
    {
        var vaultId = await SeedVaultWithMemberAsync();
        var secretId = await SeedSecretWithVersionAsync(vaultId);
        var client = CreateAuthenticatedClient();

        var response = await client.GetAsync($"/api/vaults/{vaultId}/secrets/{secretId}/versions/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
