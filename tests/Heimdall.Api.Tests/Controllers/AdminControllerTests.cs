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

public class AdminControllerTests : IClassFixture<WebApplicationFactory<Program>>, IAsyncLifetime
{
    private readonly Guid _adminUserId = Guid.NewGuid();
    private readonly Guid _orgId = Guid.NewGuid();
    private readonly WebApplicationFactory<Program> _factory;
    private readonly string _dbName = "AdminTestDb-" + Guid.NewGuid();

    public AdminControllerTests(WebApplicationFactory<Program> factory)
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

    private HttpClient CreateAdminClient()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        client.DefaultRequestHeaders.Add("X-Test-Auth", "true");
        client.DefaultRequestHeaders.Add("X-Test-UserId", _adminUserId.ToString());
        client.DefaultRequestHeaders.Add("X-Test-OrgId", _orgId.ToString());
        client.DefaultRequestHeaders.Add("X-Test-IsOrgAdmin", "true");
        return client;
    }

    private HttpClient CreateNonAdminClient()
    {
        var nonAdminId = Guid.NewGuid();
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        client.DefaultRequestHeaders.Add("X-Test-Auth", "true");
        client.DefaultRequestHeaders.Add("X-Test-UserId", nonAdminId.ToString());
        client.DefaultRequestHeaders.Add("X-Test-OrgId", _orgId.ToString());
        return client;
    }

    private async Task SeedAdminUserAsync(Guid? userId = null)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HeimdallDbContext>();
        var id = userId ?? _adminUserId;
        var user = new User(_orgId, "admin@example.com", "Admin", $"sub|{id}");
        typeof(User).GetProperty(nameof(User.IsOrgAdmin))!.SetValue(user, true, null);
        typeof(User).GetProperty(nameof(User.Id))!.SetValue(user, id, null);
        db.Users.Add(user);
        await db.SaveChangesAsync();
    }

    private async Task<Guid> SeedNonAdminUserAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HeimdallDbContext>();
        var user = new User(_orgId, $"u{Guid.NewGuid():N}@example.com", "User", $"sub|{Guid.NewGuid()}");
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user.Id;
    }

    // ─── GET /api/admin/users ──────────────────────────────────────────────────

    [Fact]
    public async Task GetUsers_AdminWithSeededData_Returns200WithUsers()
    {
        await SeedAdminUserAsync();
        var client = CreateAdminClient();

        var response = await client.GetAsync("/api/admin/users");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<PagedResult<UserDto>>();
        body!.Items.Should().NotBeEmpty();
    }

    [Fact]
    public async Task GetUsers_NonAdmin_Returns403()
    {
        var client = CreateNonAdminClient();
        var response = await client.GetAsync("/api/admin/users");
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    // ─── GET /api/admin/users/{id} ────────────────────────────────────────────

    [Fact]
    public async Task GetUser_AdminGetsExistingUser_Returns200()
    {
        await SeedAdminUserAsync();
        var targetId = await SeedNonAdminUserAsync();
        var client = CreateAdminClient();

        var response = await client.GetAsync($"/api/admin/users/{targetId}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task GetUser_AdminGetsMissingUser_Returns404()
    {
        await SeedAdminUserAsync();
        var client = CreateAdminClient();

        var response = await client.GetAsync($"/api/admin/users/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetUser_NonAdmin_Returns403()
    {
        var client = CreateNonAdminClient();
        var response = await client.GetAsync($"/api/admin/users/{Guid.NewGuid()}");
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    // ─── PATCH /api/admin/users/{id}/status ───────────────────────────────────

    [Fact]
    public async Task PatchUserStatus_AdminDeactivatesUser_Returns200()
    {
        await SeedAdminUserAsync();
        var targetId = await SeedNonAdminUserAsync();
        var client = CreateAdminClient();

        var response = await client.PatchAsJsonAsync(
            $"/api/admin/users/{targetId}/status",
            new { isActive = false });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<UserDto>();
        body!.IsActive.Should().BeFalse();
    }

    [Fact]
    public async Task PatchUserStatus_NonAdmin_Returns403()
    {
        var client = CreateNonAdminClient();
        var response = await client.PatchAsJsonAsync(
            $"/api/admin/users/{Guid.NewGuid()}/status",
            new { isActive = false });
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    // ─── GET /api/admin/vaults ────────────────────────────────────────────────

    [Fact]
    public async Task GetVaults_AdminGetsAllVaults_Returns200()
    {
        await SeedAdminUserAsync();
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HeimdallDbContext>();
            db.Vaults.Add(new Vault(_orgId, "Admin Vault " + Guid.NewGuid(), _adminUserId));
            await db.SaveChangesAsync();
        }
        var client = CreateAdminClient();

        var response = await client.GetAsync("/api/admin/vaults");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task GetVaults_NonAdmin_Returns403()
    {
        var client = CreateNonAdminClient();
        var response = await client.GetAsync("/api/admin/vaults");
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    // ─── DELETE /api/admin/vaults/{id} ────────────────────────────────────────

    [Fact]
    public async Task DeleteVault_AdminDeletesVault_Returns204()
    {
        await SeedAdminUserAsync();
        Guid vaultId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HeimdallDbContext>();
            var vault = new Vault(_orgId, "To Delete " + Guid.NewGuid(), _adminUserId);
            db.Vaults.Add(vault);
            await db.SaveChangesAsync();
            vaultId = vault.Id;
        }
        var client = CreateAdminClient();

        var response = await client.DeleteAsync($"/api/admin/vaults/{vaultId}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task DeleteVault_NonAdmin_Returns403()
    {
        var client = CreateNonAdminClient();
        var response = await client.DeleteAsync($"/api/admin/vaults/{Guid.NewGuid()}");
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    // ─── GET /api/admin/audit ─────────────────────────────────────────────────

    [Fact]
    public async Task GetAudit_AdminGetsOrgAuditLog_Returns200()
    {
        await SeedAdminUserAsync();
        var client = CreateAdminClient();

        var response = await client.GetAsync("/api/admin/audit");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task GetAudit_NonAdmin_Returns403()
    {
        var client = CreateNonAdminClient();
        var response = await client.GetAsync("/api/admin/audit");
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
