using FluentAssertions;
using Heimdall.Application.Interfaces.Persistence;
using Heimdall.Application.Queries.ServiceAccounts;
using Heimdall.Domain.Entities;
using Heimdall.Domain.Enums;
using Heimdall.Domain.Exceptions;
using NSubstitute;

namespace Heimdall.Application.Tests.Queries;

public class ListServiceAccountsQueryHandlerTests
{
    private readonly IVaultMemberRepository _memberRepo = Substitute.For<IVaultMemberRepository>();
    private readonly IServiceAccountRepository _saRepo = Substitute.For<IServiceAccountRepository>();

    private ListServiceAccountsQueryHandler CreateHandler() =>
        new(_memberRepo, _saRepo);

    private static VaultMember MakeMember(Guid vaultId, Guid userId, VaultRole role) =>
        new(vaultId, userId, role, "wvek", userId);

    private static ServiceAccount MakeSa(Guid vaultId, string name) =>
        new(vaultId, name, ServiceAccountType.ReadOnly, Guid.NewGuid().ToString("N"));

    [Fact]
    public async Task Handle_OwnerListsServiceAccounts_ReturnsList()
    {
        var vaultId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var sas = new List<ServiceAccount>
        {
            MakeSa(vaultId, "Bot A"),
            MakeSa(vaultId, "Bot B"),
        };
        _memberRepo.GetByVaultAndUserAsync(vaultId, userId, Arg.Any<CancellationToken>())
            .Returns(MakeMember(vaultId, userId, VaultRole.Owner));
        _saRepo.GetByVaultIdAsync(vaultId, Arg.Any<CancellationToken>()).Returns(sas);

        var result = await CreateHandler().Handle(new ListServiceAccountsQuery(vaultId, userId));

        result.Should().HaveCount(2);
        result.Select(r => r.Name).Should().Contain(["Bot A", "Bot B"]);
    }

    [Fact]
    public async Task Handle_ManagerListsServiceAccounts_ReturnsList()
    {
        var vaultId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        _memberRepo.GetByVaultAndUserAsync(vaultId, userId, Arg.Any<CancellationToken>())
            .Returns(MakeMember(vaultId, userId, VaultRole.Manager));
        _saRepo.GetByVaultIdAsync(vaultId, Arg.Any<CancellationToken>())
            .Returns([MakeSa(vaultId, "Bot C")]);

        var result = await CreateHandler().Handle(new ListServiceAccountsQuery(vaultId, userId));

        result.Should().HaveCount(1);
    }

    [Fact]
    public async Task Handle_ReaderListsServiceAccounts_ReturnsList()
    {
        var vaultId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        _memberRepo.GetByVaultAndUserAsync(vaultId, userId, Arg.Any<CancellationToken>())
            .Returns(MakeMember(vaultId, userId, VaultRole.Reader));
        _saRepo.GetByVaultIdAsync(vaultId, Arg.Any<CancellationToken>())
            .Returns([MakeSa(vaultId, "Bot D")]);

        var result = await CreateHandler().Handle(new ListServiceAccountsQuery(vaultId, userId));

        result.Should().HaveCount(1);
    }

    [Fact]
    public async Task Handle_NonMemberCannotList_ThrowsForbiddenException()
    {
        var vaultId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        _memberRepo.GetByVaultAndUserAsync(vaultId, userId, Arg.Any<CancellationToken>())
            .Returns((VaultMember?)null);

        var act = async () => await CreateHandler().Handle(new ListServiceAccountsQuery(vaultId, userId));

        await act.Should().ThrowAsync<ForbiddenException>();
    }
}
