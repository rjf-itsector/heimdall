using FluentAssertions;
using Heimdall.Application.Commands.Vaults;
using Heimdall.Application.Interfaces.Persistence;
using Heimdall.Domain.Entities;
using Heimdall.Domain.Enums;
using Heimdall.Domain.Exceptions;
using NSubstitute;

namespace Heimdall.Application.Tests.Commands;

public class ChangeMemberRoleCommandHandlerTests
{
    private readonly IVaultRepository _vaultRepo = Substitute.For<IVaultRepository>();
    private readonly IVaultMemberRepository _memberRepo = Substitute.For<IVaultMemberRepository>();
    private readonly IAuditLogRepository _auditRepo = Substitute.For<IAuditLogRepository>();

    private ChangeMemberRoleCommandHandler CreateHandler() => new(_vaultRepo, _memberRepo, _auditRepo);

    [Fact]
    public async Task Handle_OwnerChangesManagerToReader_UpdatesRole()
    {
        var ownerId = Guid.NewGuid();
        var managerId = Guid.NewGuid();
        var vaultId = Guid.NewGuid();

        var vault = new Vault(Guid.NewGuid(), "Vault", ownerId);
        var ownerMember = new VaultMember(vaultId, ownerId, VaultRole.Owner, "wvek", ownerId);
        var managerMember = new VaultMember(vaultId, managerId, VaultRole.Manager, "wvek", ownerId);
        vault.Members.Add(ownerMember);
        vault.Members.Add(managerMember);
        _vaultRepo.GetByIdWithMembersAsync(vaultId, Arg.Any<CancellationToken>()).Returns(vault);

        var command = new ChangeMemberRoleCommand(vaultId, ownerId, managerId, VaultRole.Reader);
        await CreateHandler().Handle(command, CancellationToken.None);

        managerMember.Role.Should().Be(VaultRole.Reader);
        await _memberRepo.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_DemotingLastOwner_ThrowsDomainException()
    {
        var ownerId = Guid.NewGuid();
        var vaultId = Guid.NewGuid();

        var vault = new Vault(Guid.NewGuid(), "Vault", ownerId);
        vault.Members.Add(new VaultMember(vaultId, ownerId, VaultRole.Owner, "wvek", ownerId));
        _vaultRepo.GetByIdWithMembersAsync(vaultId, Arg.Any<CancellationToken>()).Returns(vault);

        var command = new ChangeMemberRoleCommand(vaultId, ownerId, ownerId, VaultRole.Manager);
        var act = async () => await CreateHandler().Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<DomainException>().WithMessage("*last Owner*");
    }
}
