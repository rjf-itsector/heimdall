using FluentAssertions;
using Heimdall.Application.Interfaces.Persistence;
using Heimdall.Application.Queries;
using Heimdall.Domain.Entities;
using Heimdall.Domain.Enums;
using Heimdall.Domain.Exceptions;
using NSubstitute;

namespace Heimdall.Application.Tests.Commands;

public class GetVaultQueryHandlerTests
{
    private readonly IVaultRepository _vaultRepo = Substitute.For<IVaultRepository>();

    private GetVaultQueryHandler CreateHandler() => new(_vaultRepo);

    [Fact]
    public async Task Handle_MemberRequests_ReturnsVaultDto()
    {
        var userId = Guid.NewGuid();
        var vaultId = Guid.NewGuid();
        var vault = new Vault(Guid.NewGuid(), "Test Vault", userId);
        vault.Members.Add(new VaultMember(vaultId, userId, VaultRole.Owner, "wvek", userId));
        _vaultRepo.GetByIdWithMembersAsync(vaultId, Arg.Any<CancellationToken>()).Returns(vault);

        var result = await CreateHandler().Handle(new GetVaultQuery(vaultId, userId), CancellationToken.None);

        result.Should().NotBeNull();
        result.Name.Should().Be("Test Vault");
    }

    [Fact]
    public async Task Handle_VaultNotFound_ThrowsNotFoundException()
    {
        var vaultId = Guid.NewGuid();
        _vaultRepo.GetByIdWithMembersAsync(vaultId, Arg.Any<CancellationToken>()).Returns((Vault?)null);

        var act = async () => await CreateHandler().Handle(new GetVaultQuery(vaultId, Guid.NewGuid()), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_NonMemberRequests_ThrowsForbiddenException()
    {
        var ownerId = Guid.NewGuid();
        var nonMemberId = Guid.NewGuid();
        var vaultId = Guid.NewGuid();
        var vault = new Vault(Guid.NewGuid(), "Test Vault", ownerId);
        vault.Members.Add(new VaultMember(vaultId, ownerId, VaultRole.Owner, "wvek", ownerId));
        _vaultRepo.GetByIdWithMembersAsync(vaultId, Arg.Any<CancellationToken>()).Returns(vault);

        var act = async () => await CreateHandler().Handle(new GetVaultQuery(vaultId, nonMemberId), CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenException>();
    }
}
