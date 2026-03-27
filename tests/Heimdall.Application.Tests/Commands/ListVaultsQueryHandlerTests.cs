using FluentAssertions;
using Heimdall.Application.Interfaces.Persistence;
using Heimdall.Application.Queries;
using Heimdall.Domain.Entities;
using Heimdall.Domain.Enums;
using NSubstitute;

namespace Heimdall.Application.Tests.Commands;

public class ListVaultsQueryHandlerTests
{
    private readonly IVaultRepository _vaultRepo = Substitute.For<IVaultRepository>();

    private ListVaultsQueryHandler CreateHandler() => new(_vaultRepo);

    [Fact]
    public async Task Handle_ReturnsOnlyVaultsWhereUserIsMember()
    {
        var userId = Guid.NewGuid();
        var vault1 = new Vault(Guid.NewGuid(), "Vault 1", userId);
        vault1.Members.Add(new VaultMember(vault1.Id, userId, VaultRole.Owner, "wvek", userId));
        var vault2 = new Vault(Guid.NewGuid(), "Vault 2", userId);
        vault2.Members.Add(new VaultMember(vault2.Id, userId, VaultRole.Reader, "wvek", Guid.NewGuid()));

        _vaultRepo.GetByMemberUserIdAsync(userId, Arg.Any<CancellationToken>())
            .Returns([vault1, vault2]);

        var result = await CreateHandler().Handle(new ListVaultsQuery(userId), CancellationToken.None);

        result.Should().HaveCount(2);
        result.Select(v => v.Name).Should().Contain("Vault 1").And.Contain("Vault 2");
    }

    [Fact]
    public async Task Handle_NoMemberships_ReturnsEmptyList()
    {
        var userId = Guid.NewGuid();
        _vaultRepo.GetByMemberUserIdAsync(userId, Arg.Any<CancellationToken>())
            .Returns(new List<Vault>());

        var result = await CreateHandler().Handle(new ListVaultsQuery(userId), CancellationToken.None);

        result.Should().BeEmpty();
    }
}
