using FluentAssertions;
using Heimdall.Application.Commands.ServiceAccounts;
using Heimdall.Application.Interfaces.Persistence;
using Heimdall.Domain.Entities;
using Heimdall.Domain.Enums;
using Heimdall.Domain.Exceptions;
using NSubstitute;

namespace Heimdall.Application.Tests.Commands;

public class RevokeServiceAccountCommandHandlerTests
{
    private readonly IVaultMemberRepository _memberRepo = Substitute.For<IVaultMemberRepository>();
    private readonly IServiceAccountRepository _saRepo = Substitute.For<IServiceAccountRepository>();
    private readonly IAuditLogRepository _auditRepo = Substitute.For<IAuditLogRepository>();

    private RevokeServiceAccountCommandHandler CreateHandler() =>
        new(_memberRepo, _saRepo, _auditRepo);

    private static VaultMember MakeMember(Guid vaultId, Guid userId, VaultRole role) =>
        new(vaultId, userId, role, "wvek", userId);

    private static ServiceAccount MakeSa(Guid vaultId, Guid id)
    {
        var sa = new ServiceAccount(vaultId, "Bot", ServiceAccountType.ReadOnly, Guid.NewGuid().ToString("N"));
        return sa;
    }

    [Fact]
    public async Task Handle_OwnerRevokesServiceAccount_DeactivatesSa()
    {
        var vaultId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var saId = Guid.NewGuid();
        var sa = MakeSa(vaultId, saId);
        _memberRepo.GetByVaultAndUserAsync(vaultId, userId, Arg.Any<CancellationToken>())
            .Returns(MakeMember(vaultId, userId, VaultRole.Owner));
        _saRepo.GetByIdAsync(saId, Arg.Any<CancellationToken>()).Returns(sa);
        _auditRepo.GetLastSequenceNumberAsync(Arg.Any<CancellationToken>()).Returns(0L);

        sa.IsActive.Should().BeTrue();

        var command = new RevokeServiceAccountCommand(saId, vaultId, userId, Guid.NewGuid());
        await CreateHandler().Handle(command);

        sa.IsActive.Should().BeFalse();
    }

    [Fact]
    public async Task Handle_ManagerRevokesServiceAccount_Succeeds()
    {
        var vaultId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var saId = Guid.NewGuid();
        var sa = MakeSa(vaultId, saId);
        _memberRepo.GetByVaultAndUserAsync(vaultId, userId, Arg.Any<CancellationToken>())
            .Returns(MakeMember(vaultId, userId, VaultRole.Manager));
        _saRepo.GetByIdAsync(saId, Arg.Any<CancellationToken>()).Returns(sa);
        _auditRepo.GetLastSequenceNumberAsync(Arg.Any<CancellationToken>()).Returns(0L);

        var command = new RevokeServiceAccountCommand(saId, vaultId, userId, Guid.NewGuid());
        await CreateHandler().Handle(command);

        sa.IsActive.Should().BeFalse();
    }

    [Fact]
    public async Task Handle_ReaderCannotRevoke_ThrowsForbiddenException()
    {
        var vaultId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        _memberRepo.GetByVaultAndUserAsync(vaultId, userId, Arg.Any<CancellationToken>())
            .Returns(MakeMember(vaultId, userId, VaultRole.Reader));

        var command = new RevokeServiceAccountCommand(Guid.NewGuid(), vaultId, userId, Guid.NewGuid());
        var act = async () => await CreateHandler().Handle(command);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Handle_Revoke_WritesAuditEntry()
    {
        var vaultId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var orgId = Guid.NewGuid();
        var saId = Guid.NewGuid();
        var sa = MakeSa(vaultId, saId);
        _memberRepo.GetByVaultAndUserAsync(vaultId, userId, Arg.Any<CancellationToken>())
            .Returns(MakeMember(vaultId, userId, VaultRole.Owner));
        _saRepo.GetByIdAsync(saId, Arg.Any<CancellationToken>()).Returns(sa);
        _auditRepo.GetLastSequenceNumberAsync(Arg.Any<CancellationToken>()).Returns(3L);

        var command = new RevokeServiceAccountCommand(saId, vaultId, userId, orgId);
        await CreateHandler().Handle(command);

        await _auditRepo.Received(1).AppendAsync(
            Arg.Is<AuditLogEntry>(e =>
                e.Action == "service_account.revoked" &&
                e.VaultId == vaultId &&
                e.SequenceNumber == 4L),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_SaInDifferentVault_ThrowsNotFoundException()
    {
        var vaultId = Guid.NewGuid();
        var otherVaultId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var saId = Guid.NewGuid();
        var sa = MakeSa(otherVaultId, saId);
        _memberRepo.GetByVaultAndUserAsync(vaultId, userId, Arg.Any<CancellationToken>())
            .Returns(MakeMember(vaultId, userId, VaultRole.Owner));
        _saRepo.GetByIdAsync(saId, Arg.Any<CancellationToken>()).Returns(sa);

        var command = new RevokeServiceAccountCommand(saId, vaultId, userId, Guid.NewGuid());
        var act = async () => await CreateHandler().Handle(command);

        await act.Should().ThrowAsync<NotFoundException>();
    }
}
