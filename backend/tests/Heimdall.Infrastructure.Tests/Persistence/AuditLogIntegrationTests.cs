using FluentAssertions;
using Heimdall.Application.Commands.Secrets;
using Heimdall.Application.Commands.Vaults;
using Heimdall.Domain.Entities;
using Heimdall.Domain.Enums;
using Heimdall.Infrastructure.Persistence;
using Heimdall.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Heimdall.Infrastructure.Tests.Persistence;

[Collection("Database")]
public class AuditLogIntegrationTests(DatabaseFixture fixture)
{
    private HeimdallDbContext CreateContext() => fixture.CreateContext();

    private static async Task<(Organisation org, User user, UserPublicKey key)> SeedOrgAndUserAsync(HeimdallDbContext ctx)
    {
        var org = new Organisation("IntegrationTestOrg-" + Guid.NewGuid());
        ctx.Organisations.Add(org);
        var user = new User(org.Id, $"user-{Guid.NewGuid()}@example.com", "Test User", $"sub|{Guid.NewGuid()}");
        ctx.Users.Add(user);
        var key = new UserPublicKey(user.Id, "test-pem", "RSA-4096-OAEP");
        ctx.UserPublicKeys.Add(key);
        await ctx.SaveChangesAsync();
        return (org, user, key);
    }

    [Fact]
    public async Task CreateVault_WritesVaultCreatedAuditEntry()
    {
        await using var ctx = CreateContext();
        var (org, user, _) = await SeedOrgAndUserAsync(ctx);

        var vaultRepo = new VaultRepository(ctx);
        var memberRepo = new VaultMemberRepository(ctx);
        var serverKeyRepo = new VaultServerKeyRepository(ctx);
        var userKeyRepo = new UserPublicKeyRepository(ctx);
        var auditRepo = new AuditLogRepository(ctx);

        var handler = new CreateVaultCommandHandler(vaultRepo, memberRepo, serverKeyRepo, userKeyRepo, auditRepo);
        var command = new CreateVaultCommand(user.Id, org.Id, "IntegrationVault", null, "server-wvek", "creator-wvek");

        await handler.Handle(command);

        var entries = await auditRepo.GetByOrganisationIdAsync(org.Id, 0, 10);
        entries.Should().ContainSingle(e => e.Action == "vault.created" && e.OrganisationId == org.Id);
    }

    [Fact]
    public async Task InviteMember_WritesMemberInvitedAuditEntry()
    {
        await using var ctx = CreateContext();
        var (org, owner, _) = await SeedOrgAndUserAsync(ctx);

        // Create the invited user with a public key
        var invitee = new User(org.Id, $"invitee-{Guid.NewGuid()}@example.com", "Invitee", $"sub|{Guid.NewGuid()}");
        ctx.Users.Add(invitee);
        var inviteeKey = new UserPublicKey(invitee.Id, "invitee-pem", "RSA-4096-OAEP");
        ctx.UserPublicKeys.Add(inviteeKey);

        var vault = new Vault(org.Id, "InviteTestVault-" + Guid.NewGuid(), owner.Id);
        ctx.Vaults.Add(vault);
        ctx.VaultMembers.Add(new VaultMember(vault.Id, owner.Id, VaultRole.Owner, "owner-wvek", owner.Id));
        await ctx.SaveChangesAsync();

        var vaultRepo = new VaultRepository(ctx);
        var memberRepo = new VaultMemberRepository(ctx);
        var userKeyRepo = new UserPublicKeyRepository(ctx);
        var auditRepo = new AuditLogRepository(ctx);

        var handler = new InviteMemberCommandHandler(vaultRepo, memberRepo, userKeyRepo, auditRepo);
        var command = new InviteMemberCommand(vault.Id, owner.Id, invitee.Id, VaultRole.Reader, "invitee-wvek");

        await handler.Handle(command);

        var entries = await auditRepo.GetByVaultIdAsync(vault.Id, 0, 10);
        entries.Should().ContainSingle(e => e.Action == "member.invited" && e.VaultId == vault.Id);
    }

    [Fact]
    public async Task CreateSecret_WritesSecretCreatedAuditEntry()
    {
        await using var ctx = CreateContext();
        var (org, user, _) = await SeedOrgAndUserAsync(ctx);

        var vault = new Vault(org.Id, "SecretAuditVault-" + Guid.NewGuid(), user.Id);
        ctx.Vaults.Add(vault);
        ctx.VaultMembers.Add(new VaultMember(vault.Id, user.Id, VaultRole.Owner, "wvek", user.Id));
        await ctx.SaveChangesAsync();

        var secretRepo = new SecretRepository(ctx);
        var vaultRepo = new VaultRepository(ctx);
        var memberRepo = new VaultMemberRepository(ctx);
        var auditRepo = new AuditLogRepository(ctx);

        var handler = new CreateSecretCommandHandler(secretRepo, vaultRepo, memberRepo, auditRepo);
        var command = new CreateSecretCommand(vault.Id, user.Id, "MY_SECRET", SecretType.KeyValue,
            "cipher==", "iv==", "tag==");

        await handler.Handle(command);

        var entries = await auditRepo.GetByVaultIdAsync(vault.Id, 0, 10);
        entries.Should().ContainSingle(e => e.Action == "secret.created" && e.VaultId == vault.Id);
    }
}
