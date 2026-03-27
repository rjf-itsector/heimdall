using FluentAssertions;
using Heimdall.Domain.Entities;
using Heimdall.Domain.Enums;
using Heimdall.Infrastructure.Persistence.Repositories;

namespace Heimdall.Infrastructure.Tests.Persistence;

[Collection("Database")]
public class AuditLogRepositoryTests(DatabaseFixture fixture)
{
    private AuditLogEntry MakeEntry(Guid orgId, long seq, Guid? vaultId = null)
        => new AuditLogEntry(
            sequenceNumber: seq,
            organisationId: orgId,
            actorId: orgId,
            actorType: ActorType.User,
            action: "secret.read",
            entryHmac: $"hmac-{seq}",
            vaultId: vaultId,
            previousHmac: seq > 1 ? $"hmac-{seq - 1}" : null);

    [Fact]
    public async Task AppendAsync_PersistsEntry()
    {
        await using var ctx = fixture.CreateContext();
        var repo = new AuditLogRepository(ctx);
        var orgId = Guid.NewGuid();

        var org = new Organisation("AuditOrg1");
        // Use fixed org so foreign key is valid — use entity with known id
        ctx.Organisations.Add(org);
        await ctx.SaveChangesAsync();

        var entry = MakeEntry(org.Id, 1);
        await repo.AppendAsync(entry);

        var entries = await repo.GetByOrganisationIdAsync(org.Id, 0, 10);
        entries.Should().ContainSingle(e => e.SequenceNumber == 1);
    }

    [Fact]
    public async Task GetLastSequenceNumber_ReturnsMaxSeq()
    {
        await using var ctx = fixture.CreateContext();
        var repo = new AuditLogRepository(ctx);

        var org = new Organisation("AuditOrg2");
        ctx.Organisations.Add(org);
        await ctx.SaveChangesAsync();

        await repo.AppendAsync(MakeEntry(org.Id, 10));
        await repo.AppendAsync(MakeEntry(org.Id, 11));
        await repo.AppendAsync(MakeEntry(org.Id, 12));

        var last = await repo.GetLastSequenceNumberAsync();
        last.Should().BeGreaterThanOrEqualTo(12);
    }

    [Fact]
    public async Task GetLastSequenceNumber_ReturnsNonNegative()
    {
        await using var ctx = fixture.CreateContext();
        var repo = new AuditLogRepository(ctx);

        var last = await repo.GetLastSequenceNumberAsync();
        last.Should().BeGreaterThanOrEqualTo(0);
    }

    [Fact]
    public async Task GetByVaultId_ReturnsOnlyMatchingEntries()
    {
        await using var ctx = fixture.CreateContext();
        var repo = new AuditLogRepository(ctx);

        var org = new Organisation("AuditOrg3");
        ctx.Organisations.Add(org);

        var vault = new Vault(org.Id, "AuditVault", org.Id);
        ctx.Vaults.Add(vault);
        await ctx.SaveChangesAsync();

        await repo.AppendAsync(MakeEntry(org.Id, 20, vault.Id));
        await repo.AppendAsync(MakeEntry(org.Id, 21));

        var entries = await repo.GetByVaultIdAsync(vault.Id, 0, 10);
        entries.Should().ContainSingle(e => e.SequenceNumber == 20);
    }
}
