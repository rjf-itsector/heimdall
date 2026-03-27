using FluentAssertions;
using Heimdall.Application.Commands.Vaults;
using Heimdall.Application.Interfaces.Persistence;
using Heimdall.Domain.Entities;
using Heimdall.Domain.Enums;
using Heimdall.Domain.Exceptions;
using NSubstitute;

namespace Heimdall.Application.Tests.Commands;

public class RemoveMemberCommandHandlerTests
{
    private readonly IVaultRepository _vaultRepo = Substitute.For<IVaultRepository>();
    private readonly IVaultMemberRepository _memberRepo = Substitute.For<IVaultMemberRepository>();
    private readonly IAuditLogRepository _auditRepo = Substitute.For<IAuditLogRepository>();

    private RemoveMemberCommandHandler CreateHandler() => new(_vaultRepo, _memberRepo, _auditRepo);

    [Fact]
    public async Task Handle_OwnerRemovesReader_RemovesMember()
    {
        var ownerId = Guid.NewGuid();
        var readerId = Guid.NewGuid();
        var vaultId = Guid.NewGuid();

        var vault = new Vault(Guid.NewGuid(), "Vault", ownerId);
        var ownerMember = new VaultMember(vaultId, ownerId, VaultRole.Owner, "wvek", ownerId);
        var readerMember = new VaultMember(vaultId, readerId, VaultRole.Reader, "wvek", ownerId);
        vault.Members.Add(ownerMember);
        vault.Members.Add(readerMember);
        _vaultRepo.GetByIdWithMembersAsync(vaultId, Arg.Any<CancellationToken>()).Returns(vault);

        var command = new RemoveMemberCommand(vaultId, ownerId, readerId);
        await CreateHandler().Handle(command, CancellationToken.None);

        await _memberRepo.Received(1).RemoveAsync(
            Arg.Is<VaultMember>(m => m.UserId == readerId),
            Arg.Any<CancellationToken>());
        await _memberRepo.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_RemovingLastOwner_ThrowsDomainException()
    {
        var ownerId = Guid.NewGuid();
        var vaultId = Guid.NewGuid();

        var vault = new Vault(Guid.NewGuid(), "Vault", ownerId);
        vault.Members.Add(new VaultMember(vaultId, ownerId, VaultRole.Owner, "wvek", ownerId));
        _vaultRepo.GetByIdWithMembersAsync(vaultId, Arg.Any<CancellationToken>()).Returns(vault);

        var command = new RemoveMemberCommand(vaultId, ownerId, ownerId);
        var act = async () => await CreateHandler().Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<DomainException>().WithMessage("*last Owner*");
    }

    [Fact]
    public async Task Handle_MemberRemovesThemselves_Succeeds()
    {
        var ownerId = Guid.NewGuid();
        var readerId = Guid.NewGuid();
        var vaultId = Guid.NewGuid();

        var vault = new Vault(Guid.NewGuid(), "Vault", ownerId);
        var ownerMember = new VaultMember(vaultId, ownerId, VaultRole.Owner, "wvek", ownerId);
        var readerMember = new VaultMember(vaultId, readerId, VaultRole.Reader, "wvek", ownerId);
        vault.Members.Add(ownerMember);
        vault.Members.Add(readerMember);
        _vaultRepo.GetByIdWithMembersAsync(vaultId, Arg.Any<CancellationToken>()).Returns(vault);

        // Reader removing themselves (leave vault)
        var command = new RemoveMemberCommand(vaultId, readerId, readerId);
        await CreateHandler().Handle(command, CancellationToken.None);

        await _memberRepo.Received(1).RemoveAsync(
            Arg.Is<VaultMember>(m => m.UserId == readerId),
            Arg.Any<CancellationToken>());
    }
}
