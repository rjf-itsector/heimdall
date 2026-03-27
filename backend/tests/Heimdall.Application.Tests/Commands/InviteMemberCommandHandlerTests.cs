using FluentAssertions;
using Heimdall.Application.Commands.Vaults;
using Heimdall.Application.Interfaces.Persistence;
using Heimdall.Domain.Entities;
using Heimdall.Domain.Enums;
using Heimdall.Domain.Exceptions;
using NSubstitute;

namespace Heimdall.Application.Tests.Commands;

public class InviteMemberCommandHandlerTests
{
    private readonly IVaultRepository _vaultRepo = Substitute.For<IVaultRepository>();
    private readonly IVaultMemberRepository _memberRepo = Substitute.For<IVaultMemberRepository>();
    private readonly IUserRepository _userRepo = Substitute.For<IUserRepository>();
    private readonly IUserPublicKeyRepository _userPublicKeyRepo = Substitute.For<IUserPublicKeyRepository>();
    private readonly IAuditLogRepository _auditRepo = Substitute.For<IAuditLogRepository>();

    private InviteMemberCommandHandler CreateHandler() =>
        new(_vaultRepo, _memberRepo, _userRepo, _userPublicKeyRepo, _auditRepo);

    private static Vault CreateVaultWithMember(Guid vaultId, Guid ownerId, VaultRole role = VaultRole.Owner)
    {
        var vault = new Vault(Guid.NewGuid(), "Test Vault", ownerId);
        vault.Members.Add(new VaultMember(vaultId, ownerId, role, "wvek", ownerId));
        return vault;
    }

    [Fact]
    public async Task Handle_OwnerInvitesNewMember_AddsMember()
    {
        var ownerId = Guid.NewGuid();
        var targetId = Guid.NewGuid();
        var vaultId = Guid.NewGuid();
        var vault = CreateVaultWithMember(vaultId, ownerId, VaultRole.Owner);
        _vaultRepo.GetByIdWithMembersAsync(vaultId, Arg.Any<CancellationToken>()).Returns(vault);
        _userPublicKeyRepo.GetActiveByUserIdAsync(targetId, Arg.Any<CancellationToken>())
            .Returns([new UserPublicKey(targetId, "key", "RSA-4096-OAEP")]);

        var command = new InviteMemberCommand(vaultId, ownerId, targetId, VaultRole.Reader, "new-wvek");
        var result = await CreateHandler().Handle(command, CancellationToken.None);

        await _memberRepo.Received(1).AddAsync(
            Arg.Is<VaultMember>(m => m.UserId == targetId && m.Role == VaultRole.Reader),
            Arg.Any<CancellationToken>());
        result.UserId.Should().Be(targetId);
        result.Role.Should().Be(VaultRole.Reader);
    }

    [Fact]
    public async Task Handle_ManagerInvitesReader_Succeeds()
    {
        var managerId = Guid.NewGuid();
        var targetId = Guid.NewGuid();
        var vaultId = Guid.NewGuid();
        var vault = CreateVaultWithMember(vaultId, managerId, VaultRole.Manager);
        _vaultRepo.GetByIdWithMembersAsync(vaultId, Arg.Any<CancellationToken>()).Returns(vault);
        _userPublicKeyRepo.GetActiveByUserIdAsync(targetId, Arg.Any<CancellationToken>())
            .Returns([new UserPublicKey(targetId, "key", "RSA-4096-OAEP")]);

        var command = new InviteMemberCommand(vaultId, managerId, targetId, VaultRole.Reader, "new-wvek");

        var act = async () => await CreateHandler().Handle(command, CancellationToken.None);
        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task Handle_ManagerInvitesAsOwner_ThrowsForbiddenException()
    {
        var managerId = Guid.NewGuid();
        var targetId = Guid.NewGuid();
        var vaultId = Guid.NewGuid();
        var vault = CreateVaultWithMember(vaultId, managerId, VaultRole.Manager);
        _vaultRepo.GetByIdWithMembersAsync(vaultId, Arg.Any<CancellationToken>()).Returns(vault);

        var command = new InviteMemberCommand(vaultId, managerId, targetId, VaultRole.Owner, "new-wvek");
        var act = async () => await CreateHandler().Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Handle_DuplicateMember_ThrowsConflictException()
    {
        var ownerId = Guid.NewGuid();
        var existingMemberId = Guid.NewGuid();
        var vaultId = Guid.NewGuid();
        var vault = CreateVaultWithMember(vaultId, ownerId, VaultRole.Owner);
        vault.Members.Add(new VaultMember(vaultId, existingMemberId, VaultRole.Reader, "wvek", ownerId));
        _vaultRepo.GetByIdWithMembersAsync(vaultId, Arg.Any<CancellationToken>()).Returns(vault);

        var command = new InviteMemberCommand(vaultId, ownerId, existingMemberId, VaultRole.Reader, "wvek");
        var act = async () => await CreateHandler().Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task Handle_TargetUserHasNoPublicKey_ThrowsForbiddenException()
    {
        var ownerId = Guid.NewGuid();
        var targetId = Guid.NewGuid();
        var vaultId = Guid.NewGuid();
        var vault = CreateVaultWithMember(vaultId, ownerId, VaultRole.Owner);
        _vaultRepo.GetByIdWithMembersAsync(vaultId, Arg.Any<CancellationToken>()).Returns(vault);
        _userPublicKeyRepo.GetActiveByUserIdAsync(targetId, Arg.Any<CancellationToken>())
            .Returns(new List<UserPublicKey>());

        var command = new InviteMemberCommand(vaultId, ownerId, targetId, VaultRole.Reader, "wvek");
        var act = async () => await CreateHandler().Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenException>();
    }
}
