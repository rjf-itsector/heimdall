using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Heimdall.Api.Tests.Helpers;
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

public class VaultMembersControllerTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly Guid _testUserId = Guid.NewGuid();
    private readonly Guid _testOrgId = Guid.NewGuid();
    private readonly WebApplicationFactory<Program> _factory;
    private readonly string _dbName = "VaultMembersTestDb-" + Guid.NewGuid();

    public VaultMembersControllerTests(WebApplicationFactory<Program> factory)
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

    private HttpClient CreateAuthenticatedClient()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        client.DefaultRequestHeaders.Add("X-Test-Auth", "true");
        client.DefaultRequestHeaders.Add("X-Test-UserId", _testUserId.ToString());
        client.DefaultRequestHeaders.Add("X-Test-OrgId", _testOrgId.ToString());
        return client;
    }

    private async Task<Guid> SeedVaultAsync(Guid memberUserId, VaultRole role)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HeimdallDbContext>();
        var vault = new Vault(_testOrgId, "Vault " + Guid.NewGuid(), _testUserId);
        db.Vaults.Add(vault);
        db.VaultMembers.Add(new VaultMember(vault.Id, memberUserId, role, "wvek", _testUserId));
        await db.SaveChangesAsync();
        return vault.Id;
    }

    private async Task SeedInviteeKeyAsync(Guid inviteeId)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HeimdallDbContext>();
        db.UserPublicKeys.Add(new UserPublicKey(inviteeId, "key-pem", "RSA-4096-OAEP"));
        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task PostMember_OwnerInvites_Returns201()
    {
        var vaultId = await SeedVaultAsync(_testUserId, VaultRole.Owner);
        var inviteeId = Guid.NewGuid();
        await SeedInviteeKeyAsync(inviteeId);
        var client = CreateAuthenticatedClient();

        var body = new { userId = inviteeId, role = (int)VaultRole.Reader, wrappedVek = "invitee-wvek" };
        var response = await client.PostAsJsonAsync($"/api/vaults/{vaultId}/members", body);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    public async Task PostMember_ReaderTriesToInvite_Returns403()
    {
        var vaultId = await SeedVaultAsync(_testUserId, VaultRole.Reader);
        var inviteeId = Guid.NewGuid();
        var client = CreateAuthenticatedClient();

        var body = new { userId = inviteeId, role = (int)VaultRole.Reader, wrappedVek = "invitee-wvek" };
        var response = await client.PostAsJsonAsync($"/api/vaults/{vaultId}/members", body);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task PutMemberRole_OwnerChangesRole_Returns204()
    {
        var memberId = Guid.NewGuid();
        var vaultId = await SeedVaultAsync(_testUserId, VaultRole.Owner);
        // Add a second member (Manager) to change role of
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HeimdallDbContext>();
            db.VaultMembers.Add(new VaultMember(vaultId, memberId, VaultRole.Manager, "wvek", _testUserId));
            await db.SaveChangesAsync();
        }
        var client = CreateAuthenticatedClient();

        var body = new { newRole = (int)VaultRole.Reader };
        var response = await client.PutAsJsonAsync($"/api/vaults/{vaultId}/members/{memberId}", body);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task DeleteMember_OwnerRemovesMember_Returns204()
    {
        var memberId = Guid.NewGuid();
        var vaultId = await SeedVaultAsync(_testUserId, VaultRole.Owner);
        // Add a second member to remove
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HeimdallDbContext>();
            db.VaultMembers.Add(new VaultMember(vaultId, memberId, VaultRole.Reader, "wvek", _testUserId));
            await db.SaveChangesAsync();
        }
        var client = CreateAuthenticatedClient();

        var response = await client.DeleteAsync($"/api/vaults/{vaultId}/members/{memberId}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task GetMemberPublicKey_OwnerGetsKey_Returns200()
    {
        var memberId = Guid.NewGuid();
        var vaultId = await SeedVaultAsync(_testUserId, VaultRole.Owner);
        await SeedInviteeKeyAsync(memberId);
        var client = CreateAuthenticatedClient();

        var response = await client.GetAsync($"/api/vaults/{vaultId}/members/{memberId}/public-key");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var content = await response.Content.ReadFromJsonAsync<PublicKeyResponse>();
        content!.PublicKeySpki.Should().Be("key-pem");
    }

    [Fact]
    public async Task GetMemberPublicKey_ReaderTriesToGetKey_Returns403()
    {
        var vaultId = await SeedVaultAsync(_testUserId, VaultRole.Reader);
        var memberId = Guid.NewGuid();
        var client = CreateAuthenticatedClient();

        var response = await client.GetAsync($"/api/vaults/{vaultId}/members/{memberId}/public-key");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task GetMyWrappedVek_MemberGetsKey_Returns200()
    {
        var vaultId = await SeedVaultAsync(_testUserId, VaultRole.Owner);
        var client = CreateAuthenticatedClient();

        var response = await client.GetAsync($"/api/vaults/{vaultId}/members/my-key");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var content = await response.Content.ReadFromJsonAsync<WrappedVekResponse>();
        content!.WrappedVekBase64.Should().Be("wvek");
    }

    [Fact]
    public async Task GetMyWrappedVek_NonMember_Returns403()
    {
        // Create a vault where the test user is NOT a member
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HeimdallDbContext>();
        var otherUserId = Guid.NewGuid();
        var vault = new Vault(_testOrgId, "Other Vault " + Guid.NewGuid(), otherUserId);
        db.Vaults.Add(vault);
        db.VaultMembers.Add(new VaultMember(vault.Id, otherUserId, VaultRole.Owner, "wvek", otherUserId));
        await db.SaveChangesAsync();

        var client = CreateAuthenticatedClient();
        var response = await client.GetAsync($"/api/vaults/{vault.Id}/members/my-key");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    private record PublicKeyResponse(string PublicKeySpki);
    private record WrappedVekResponse(string WrappedVekBase64);
}
