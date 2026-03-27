using FluentAssertions;
using Heimdall.Domain.Entities;
using Heimdall.Domain.Enums;
using Heimdall.Infrastructure.Persistence;
using Heimdall.Infrastructure.Persistence.Repositories;

namespace Heimdall.Infrastructure.Tests.Persistence;

[Collection("Database")]
public class VaultRepositoryTests(DatabaseFixture fixture)
{
    [Fact]
    public async Task AddVault_CanBeRetrievedById()
    {
        await using var ctx = fixture.CreateContext();
        var repo = new VaultRepository(ctx);

        var org = new Organisation("TestOrg");
        ctx.Organisations.Add(org);
        await ctx.SaveChangesAsync();

        var vault = new Vault(org.Id, "MyVault", org.Id);
        await repo.AddAsync(vault);
        await repo.SaveChangesAsync();

        var found = await repo.GetByIdAsync(vault.Id);
        found.Should().NotBeNull();
        found!.Name.Should().Be("MyVault");
    }

    [Fact]
    public async Task GetByOrganisationId_ExcludesSoftDeleted()
    {
        await using var ctx = fixture.CreateContext();
        var repo = new VaultRepository(ctx);

        var org = new Organisation("TestOrg2");
        ctx.Organisations.Add(org);
        await ctx.SaveChangesAsync();

        var v1 = new Vault(org.Id, "Active", org.Id);
        var v2 = new Vault(org.Id, "Deleted", org.Id);
        v2.SoftDelete();
        await repo.AddAsync(v1);
        await repo.AddAsync(v2);
        await repo.SaveChangesAsync();

        var list = await repo.GetByOrganisationIdAsync(org.Id);
        list.Should().ContainSingle(v => v.Name == "Active");
        list.Should().NotContain(v => v.Name == "Deleted");
    }

    [Fact]
    public async Task ExistsByName_ReturnsTrueForExistingName()
    {
        await using var ctx = fixture.CreateContext();
        var repo = new VaultRepository(ctx);

        var org = new Organisation("TestOrg3");
        ctx.Organisations.Add(org);
        await ctx.SaveChangesAsync();

        await repo.AddAsync(new Vault(org.Id, "Exists", org.Id));
        await repo.SaveChangesAsync();

        (await repo.ExistsByNameAsync(org.Id, "Exists")).Should().BeTrue();
        (await repo.ExistsByNameAsync(org.Id, "DoesNotExist")).Should().BeFalse();
    }

    [Fact]
    public async Task GetByIdWithMembers_IncludesMembers()
    {
        await using var ctx = fixture.CreateContext();
        var repo = new VaultRepository(ctx);

        var org = new Organisation("TestOrg4");
        ctx.Organisations.Add(org);

        var user = new User(org.Id, "member@test.com", "Member User", "sub-member");
        ctx.Users.Add(user);
        await ctx.SaveChangesAsync();

        var vault = new Vault(org.Id, "VaultWithMembers", org.Id);
        await repo.AddAsync(vault);
        await repo.SaveChangesAsync();

        ctx.VaultMembers.Add(new VaultMember(vault.Id, user.Id, VaultRole.Reader, "wrapped==", org.Id));
        await ctx.SaveChangesAsync();

        var found = await repo.GetByIdWithMembersAsync(vault.Id);
        found.Should().NotBeNull();
        found!.Members.Should().HaveCount(1);
    }
}
