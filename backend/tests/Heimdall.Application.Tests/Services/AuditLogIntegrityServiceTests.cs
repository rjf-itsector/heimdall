using FluentAssertions;
using Heimdall.Application.Services;
using Heimdall.Domain.Entities;
using Heimdall.Domain.Enums;
using Heimdall.Infrastructure.Services;
using Microsoft.Extensions.Configuration;

namespace Heimdall.Application.Tests.Services;

public class AuditLogIntegrityServiceTests
{
    // 32 bytes as base64 = "AAECAwQFBgcICQoLDA0ODxAREhMUFRYXGBkaGxwdHh8="
    private static readonly string TestKeyBase64 =
        Convert.ToBase64String(Enumerable.Range(0, 32).Select(i => (byte)i).ToArray());

    private static IAuditLogIntegrityService CreateService()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["AuditLog:HmacKey"] = TestKeyBase64 })
            .Build();
        return new AuditLogIntegrityService(config);
    }

    private static List<AuditLogEntry> BuildValidChain(IAuditLogIntegrityService svc, Guid orgId, Guid actorId, int count)
    {
        var entries = new List<AuditLogEntry>();
        string? prevHmac = null;

        for (var i = 1; i <= count; i++)
        {
            var createdAt = new DateTime(2025, 1, i, 0, 0, 0, DateTimeKind.Utc);
            var hmac = svc.ComputeHmac(prevHmac, "vault.created", actorId, null, createdAt);
            var entry = new AuditLogEntry(i, orgId, actorId, ActorType.User, "vault.created", hmac,
                previousHmac: prevHmac, createdAt: createdAt);
            entries.Add(entry);
            prevHmac = hmac;
        }

        return entries;
    }

    [Fact]
    public void ComputeHmac_ReturnsDeterministicResult()
    {
        var svc = CreateService();
        var actorId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var createdAt = new DateTime(2025, 3, 1, 0, 0, 0, DateTimeKind.Utc);

        var hmac1 = svc.ComputeHmac(null, "vault.created", actorId, null, createdAt);
        var hmac2 = svc.ComputeHmac(null, "vault.created", actorId, null, createdAt);

        hmac1.Should().Be(hmac2);
        hmac1.Should().NotBeEmpty();
    }

    [Fact]
    public void ComputeHmac_DifferentInputs_ProduceDifferentResults()
    {
        var svc = CreateService();
        var actorId = Guid.NewGuid();
        var createdAt = DateTime.UtcNow;

        var hmac1 = svc.ComputeHmac(null, "vault.created", actorId, null, createdAt);
        var hmac2 = svc.ComputeHmac("prev-hmac", "vault.created", actorId, null, createdAt);
        var hmac3 = svc.ComputeHmac(null, "secret.deleted", actorId, null, createdAt);

        hmac1.Should().NotBe(hmac2);
        hmac1.Should().NotBe(hmac3);
    }

    [Fact]
    public async Task VerifyChain_EmptyChain_ReturnsTrue()
    {
        var svc = CreateService();

        var result = await svc.VerifyChainAsync([]);

        result.Should().BeTrue();
    }

    [Fact]
    public async Task VerifyChain_SingleValidEntry_ReturnsTrue()
    {
        var svc = CreateService();
        var orgId = Guid.NewGuid();
        var actorId = Guid.NewGuid();
        var createdAt = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        var hmac = svc.ComputeHmac(null, "vault.created", actorId, null, createdAt);
        var entry = new AuditLogEntry(1, orgId, actorId, ActorType.User, "vault.created", hmac,
            createdAt: createdAt);

        var result = await svc.VerifyChainAsync([entry]);

        result.Should().BeTrue();
    }

    [Fact]
    public async Task VerifyChain_ValidSequentialChain_ReturnsTrue()
    {
        var svc = CreateService();
        var orgId = Guid.NewGuid();
        var actorId = Guid.NewGuid();
        var chain = BuildValidChain(svc, orgId, actorId, 5);

        var result = await svc.VerifyChainAsync(chain);

        result.Should().BeTrue();
    }

    [Fact]
    public async Task VerifyChain_EntryWithTamperedHmac_ReturnsFalse()
    {
        var svc = CreateService();
        var orgId = Guid.NewGuid();
        var actorId = Guid.NewGuid();
        var createdAt = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        // Create entry with a deliberately wrong (tampered) HMAC stored
        var entry = new AuditLogEntry(1, orgId, actorId, ActorType.User, "vault.created", "tampered-wrong-hmac");

        var result = await svc.VerifyChainAsync([entry]);

        result.Should().BeFalse();
    }

    [Fact]
    public async Task VerifyChain_EntryDeletedFromMiddle_ReturnsFalse()
    {
        var svc = CreateService();
        var orgId = Guid.NewGuid();
        var actorId = Guid.NewGuid();
        var chain = BuildValidChain(svc, orgId, actorId, 3);

        // Remove the middle entry — entry[2]'s PreviousHmac will no longer match entry[0]'s EntryHmac
        var withMiddleRemoved = new[] { chain[0], chain[2] };

        var result = await svc.VerifyChainAsync(withMiddleRemoved);

        result.Should().BeFalse();
    }

    [Fact]
    public async Task VerifyChain_FirstEntryHasNonNullPreviousHmac_ReturnsFalse()
    {
        var svc = CreateService();
        var orgId = Guid.NewGuid();
        var actorId = Guid.NewGuid();
        var createdAt = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        // First entry should have null/empty previousHmac; "some-prev-hmac" is wrong
        var hmac = svc.ComputeHmac("some-prev-hmac", "vault.created", actorId, null, createdAt);
        var entry = new AuditLogEntry(1, orgId, actorId, ActorType.User, "vault.created", hmac,
            previousHmac: "some-prev-hmac");

        var result = await svc.VerifyChainAsync([entry]);

        result.Should().BeFalse();
    }
}
