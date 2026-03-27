using FluentAssertions;
using Heimdall.Domain.Entities;
using Heimdall.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Heimdall.Infrastructure.Tests.Persistence;

[Collection("Database")]
public class UserRepositoryTests(DatabaseFixture fixture)
{
    [Fact]
    public async Task AddUser_CanBeRetrievedByOidcSubject()
    {
        await using var ctx = fixture.CreateContext();
        var repo = new UserRepository(ctx);

        var org = new Organisation("UserOrg1");
        ctx.Organisations.Add(org);
        await ctx.SaveChangesAsync();

        var user = new User(org.Id, "alice@example.com", "Alice", "sub-alice-1");
        await repo.AddAsync(user);
        await repo.SaveChangesAsync();

        var found = await repo.GetByOidcSubjectAsync(org.Id, "sub-alice-1");
        found.Should().NotBeNull();
        found!.Email.Should().Be("alice@example.com");
    }

    [Fact]
    public async Task GetByEmail_ReturnsCorrectUser()
    {
        await using var ctx = fixture.CreateContext();
        var repo = new UserRepository(ctx);

        var org = new Organisation("UserOrg2");
        ctx.Organisations.Add(org);
        await ctx.SaveChangesAsync();

        var user = new User(org.Id, "bob@example.com", "Bob", "sub-bob-1");
        await repo.AddAsync(user);
        await repo.SaveChangesAsync();

        var found = await repo.GetByEmailAsync(org.Id, "bob@example.com");
        found.Should().NotBeNull();
        found!.OidcSubject.Should().Be("sub-bob-1");
    }

    [Fact]
    public async Task GetByOrganisationId_ReturnsOnlyOrgUsers()
    {
        await using var ctx = fixture.CreateContext();
        var repo = new UserRepository(ctx);

        var org1 = new Organisation("UserOrg3");
        var org2 = new Organisation("UserOrg4");
        ctx.Organisations.AddRange(org1, org2);
        await ctx.SaveChangesAsync();

        await repo.AddAsync(new User(org1.Id, "carol@example.com", "Carol", "sub-carol"));
        await repo.AddAsync(new User(org2.Id, "dave@example.com", "Dave", "sub-dave"));
        await repo.SaveChangesAsync();

        var users = await repo.GetByOrganisationIdAsync(org1.Id);
        users.Should().ContainSingle(u => u.Email == "carol@example.com");
        users.Should().NotContain(u => u.Email == "dave@example.com");
    }

    [Fact]
    public async Task AddDuplicateOidcSubjectInSameOrg_ThrowsDbUpdateException()
    {
        await using var ctx = fixture.CreateContext();
        var repo = new UserRepository(ctx);

        var org = new Organisation("UserOrg5");
        ctx.Organisations.Add(org);
        await ctx.SaveChangesAsync();

        await repo.AddAsync(new User(org.Id, "eve@example.com", "Eve", "sub-eve"));
        await repo.SaveChangesAsync();

        await repo.AddAsync(new User(org.Id, "eve2@example.com", "Eve2", "sub-eve"));
        var act = async () => await repo.SaveChangesAsync();
        await act.Should().ThrowAsync<DbUpdateException>();
    }
}
