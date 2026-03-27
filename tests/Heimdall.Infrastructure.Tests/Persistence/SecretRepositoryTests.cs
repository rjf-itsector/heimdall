using FluentAssertions;
using Heimdall.Domain.Entities;
using Heimdall.Domain.Enums;
using Heimdall.Infrastructure.Persistence.Repositories;

namespace Heimdall.Infrastructure.Tests.Persistence;

[Collection("Database")]
public class SecretRepositoryTests(DatabaseFixture fixture)
{
    private async Task<(Organisation org, Vault vault)> SeedOrgAndVaultAsync(
        Heimdall.Infrastructure.Persistence.HeimdallDbContext ctx, string orgName)
    {
        var org = new Organisation(orgName);
        ctx.Organisations.Add(org);
        await ctx.SaveChangesAsync();

        var vault = new Vault(org.Id, "Vault-" + orgName, org.Id);
        ctx.Vaults.Add(vault);
        await ctx.SaveChangesAsync();

        return (org, vault);
    }

    [Fact]
    public async Task AddSecret_CanBeRetrievedByName()
    {
        await using var ctx = fixture.CreateContext();
        var repo = new SecretRepository(ctx);

        var (org, vault) = await SeedOrgAndVaultAsync(ctx, "SecretOrg1");

        var secret = new Secret(vault.Id, "DB_PASSWORD", SecretType.KeyValue, org.Id);
        await repo.AddAsync(secret);
        await repo.SaveChangesAsync();

        var found = await repo.GetByNameAsync(vault.Id, "DB_PASSWORD");
        found.Should().NotBeNull();
        found!.Id.Should().Be(secret.Id);
    }

    [Fact]
    public async Task GetByVaultId_ExcludesSoftDeleted()
    {
        await using var ctx = fixture.CreateContext();
        var repo = new SecretRepository(ctx);

        var (org, vault) = await SeedOrgAndVaultAsync(ctx, "SecretOrg2");

        var active = new Secret(vault.Id, "ACTIVE_KEY", SecretType.KeyValue, org.Id);
        var deleted = new Secret(vault.Id, "DELETED_KEY", SecretType.KeyValue, org.Id);
        deleted.SoftDelete();
        await repo.AddAsync(active);
        await repo.AddAsync(deleted);
        await repo.SaveChangesAsync();

        var list = await repo.GetByVaultIdAsync(vault.Id);
        list.Should().ContainSingle(s => s.Name == "ACTIVE_KEY");
        list.Should().NotContain(s => s.Name == "DELETED_KEY");
    }

    [Fact]
    public async Task GetLatestVersion_ReturnsHighestVersionNumber()
    {
        await using var ctx = fixture.CreateContext();
        var repo = new SecretRepository(ctx);

        var (org, vault) = await SeedOrgAndVaultAsync(ctx, "SecretOrg3");

        var secret = new Secret(vault.Id, "API_KEY", SecretType.KeyValue, org.Id);
        ctx.Secrets.Add(secret);
        await ctx.SaveChangesAsync();

        ctx.SecretVersions.Add(new SecretVersion(secret.Id, 1, "cipher1==", "iv1==", "tag1==", org.Id));
        ctx.SecretVersions.Add(new SecretVersion(secret.Id, 2, "cipher2==", "iv2==", "tag2==", org.Id));
        ctx.SecretVersions.Add(new SecretVersion(secret.Id, 3, "cipher3==", "iv3==", "tag3==", org.Id));
        await ctx.SaveChangesAsync();

        var latest = await repo.GetLatestVersionAsync(secret.Id);
        latest.Should().NotBeNull();
        latest!.VersionNumber.Should().Be(3);
    }

    [Fact]
    public async Task GetVersions_ReturnsSortedDescending()
    {
        await using var ctx = fixture.CreateContext();
        var repo = new SecretRepository(ctx);

        var (org, vault) = await SeedOrgAndVaultAsync(ctx, "SecretOrg4");

        var secret = new Secret(vault.Id, "CERT", SecretType.File, org.Id);
        ctx.Secrets.Add(secret);
        await ctx.SaveChangesAsync();

        ctx.SecretVersions.Add(new SecretVersion(secret.Id, 1, "c1==", "iv1==", "t1==", org.Id));
        ctx.SecretVersions.Add(new SecretVersion(secret.Id, 2, "c2==", "iv2==", "t2==", org.Id));
        await ctx.SaveChangesAsync();

        var versions = await repo.GetVersionsAsync(secret.Id);
        versions.Should().HaveCount(2);
        versions[0].VersionNumber.Should().Be(2);
        versions[1].VersionNumber.Should().Be(1);
    }
}
