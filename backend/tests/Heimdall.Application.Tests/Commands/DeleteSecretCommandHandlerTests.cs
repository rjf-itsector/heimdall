using FluentAssertions;
using Heimdall.Application.Commands.Secrets;
using Heimdall.Application.Interfaces.Persistence;
using Heimdall.Domain.Entities;
using Heimdall.Domain.Enums;
using Heimdall.Domain.Exceptions;
using NSubstitute;

namespace Heimdall.Application.Tests.Commands;

public class DeleteSecretCommandHandlerTests
{
    private readonly ISecretRepository _secretRepo = Substitute.For<ISecretRepository>();
    private readonly IVaultRepository _vaultRepo = Substitute.For<IVaultRepository>();
    private readonly IVaultMemberRepository _memberRepo = Substitute.For<IVaultMemberRepository>();
    private readonly IAuditLogRepository _auditRepo = Substitute.For<IAuditLogRepository>();

    private DeleteSecretCommandHandler CreateHandler() => new(_secretRepo, _vaultRepo, _memberRepo, _auditRepo);

    private static VaultMember MakeMember(Guid vaultId, Guid userId, VaultRole role) =>
        new(vaultId, userId, role, "wvek", userId);

    private static Secret MakeSecret(Guid vaultId, Guid createdBy) =>
        new(vaultId, "MY_SECRET", SecretType.KeyValue, createdBy);

    [Fact]
    public async Task Handle_ValidCommand_SoftDeletesSecret()
    {
        var userId = Guid.NewGuid();
        var vaultId = Guid.NewGuid();
        var secret = MakeSecret(vaultId, userId);
        var member = MakeMember(vaultId, userId, VaultRole.Owner);

        _memberRepo.GetByVaultAndUserAsync(vaultId, userId, Arg.Any<CancellationToken>()).Returns(member);
        _secretRepo.GetByIdAsync(secret.Id, Arg.Any<CancellationToken>()).Returns(secret);

        var command = new DeleteSecretCommand(secret.Id, vaultId, userId);
        await CreateHandler().Handle(command);

        secret.IsDeleted.Should().BeTrue();
        await _secretRepo.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ReaderRole_ThrowsForbiddenException()
    {
        var userId = Guid.NewGuid();
        var vaultId = Guid.NewGuid();
        var member = MakeMember(vaultId, userId, VaultRole.Reader);
        _memberRepo.GetByVaultAndUserAsync(vaultId, userId, Arg.Any<CancellationToken>()).Returns(member);

        var command = new DeleteSecretCommand(Guid.NewGuid(), vaultId, userId);
        var act = async () => await CreateHandler().Handle(command);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Handle_UserNotMember_ThrowsForbiddenException()
    {
        var userId = Guid.NewGuid();
        var vaultId = Guid.NewGuid();
        _memberRepo.GetByVaultAndUserAsync(vaultId, userId, Arg.Any<CancellationToken>()).Returns((VaultMember?)null);

        var command = new DeleteSecretCommand(Guid.NewGuid(), vaultId, userId);
        var act = async () => await CreateHandler().Handle(command);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Handle_SecretNotFound_ThrowsNotFoundException()
    {
        var userId = Guid.NewGuid();
        var vaultId = Guid.NewGuid();
        var secretId = Guid.NewGuid();
        var member = MakeMember(vaultId, userId, VaultRole.Owner);
        _memberRepo.GetByVaultAndUserAsync(vaultId, userId, Arg.Any<CancellationToken>()).Returns(member);
        _secretRepo.GetByIdAsync(secretId, Arg.Any<CancellationToken>()).Returns((Secret?)null);

        var command = new DeleteSecretCommand(secretId, vaultId, userId);
        var act = async () => await CreateHandler().Handle(command);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_SecretBelongsToDifferentVault_ThrowsNotFoundException()
    {
        var userId = Guid.NewGuid();
        var vaultId = Guid.NewGuid();
        var differentVaultId = Guid.NewGuid();
        var secret = MakeSecret(differentVaultId, userId); // belongs to a different vault
        var member = MakeMember(vaultId, userId, VaultRole.Owner);

        _memberRepo.GetByVaultAndUserAsync(vaultId, userId, Arg.Any<CancellationToken>()).Returns(member);
        _secretRepo.GetByIdAsync(secret.Id, Arg.Any<CancellationToken>()).Returns(secret);

        var command = new DeleteSecretCommand(secret.Id, vaultId, userId);
        var act = async () => await CreateHandler().Handle(command);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_AlreadyDeletedSecret_ThrowsDomainException()
    {
        var userId = Guid.NewGuid();
        var vaultId = Guid.NewGuid();
        var secret = MakeSecret(vaultId, userId);
        secret.SoftDelete(); // already deleted
        var member = MakeMember(vaultId, userId, VaultRole.Owner);

        _memberRepo.GetByVaultAndUserAsync(vaultId, userId, Arg.Any<CancellationToken>()).Returns(member);
        _secretRepo.GetByIdAsync(secret.Id, Arg.Any<CancellationToken>()).Returns(secret);

        var command = new DeleteSecretCommand(secret.Id, vaultId, userId);
        var act = async () => await CreateHandler().Handle(command);

        await act.Should().ThrowAsync<DomainException>().WithMessage("*already deleted*");
    }
}
