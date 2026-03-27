using FluentAssertions;
using Heimdall.Application.Interfaces.Persistence;
using Heimdall.Application.Queries.Admin;
using Heimdall.Domain.Entities;
using Heimdall.Domain.Exceptions;
using NSubstitute;

namespace Heimdall.Application.Tests.Queries;

public class AdminListVaultsQueryHandlerTests
{
    private readonly IVaultRepository _vaultRepo = Substitute.For<IVaultRepository>();
    private readonly IUserRepository _userRepo = Substitute.For<IUserRepository>();

    private AdminListVaultsQueryHandler CreateHandler() => new(_vaultRepo, _userRepo);

    private static User MakeAdmin(Guid orgId)
    {
        var u = new User(orgId, "admin@example.com", "Admin", "sub|admin");
        typeof(User).GetProperty(nameof(User.IsOrgAdmin))!.SetValue(u, true, null);
        return u;
    }

    private static User MakeUser(Guid orgId)
        => new(orgId, "user@example.com", "User", "sub|user");

    [Fact]
    public async Task Handle_AdminListsAllVaults_IncludesSoftDeleted()
    {
        var orgId = Guid.NewGuid();
        var adminId = Guid.NewGuid();

        var admin = MakeAdmin(orgId);
        _userRepo.GetByIdAsync(adminId, Arg.Any<CancellationToken>()).Returns(admin);

        var active = new Vault(orgId, "Active Vault", Guid.NewGuid());
        var deleted = new Vault(orgId, "Deleted Vault", Guid.NewGuid());
        deleted.SoftDelete();

        _vaultRepo.GetByOrganisationIdAsync(orgId, Arg.Any<CancellationToken>())
            .Returns(new List<Vault> { active, deleted });

        var result = await CreateHandler().Handle(new AdminListVaultsQuery(adminId, orgId));

        result.Should().HaveCount(2);
        result.Any(v => v.DeletedAt.HasValue).Should().BeTrue();
    }

    [Fact]
    public async Task Handle_NonAdminAccesses_ThrowsForbiddenException()
    {
        var orgId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var user = MakeUser(orgId);
        _userRepo.GetByIdAsync(userId, Arg.Any<CancellationToken>()).Returns(user);

        var act = async () => await CreateHandler().Handle(new AdminListVaultsQuery(userId, orgId));

        await act.Should().ThrowAsync<ForbiddenException>();
    }
}
