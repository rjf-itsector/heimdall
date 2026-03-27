using FluentAssertions;
using Heimdall.Application.Commands.Secrets;
using Heimdall.Application.Interfaces.Persistence;
using Heimdall.Domain.Entities;
using Heimdall.Domain.Enums;
using Heimdall.Domain.Exceptions;
using NSubstitute;

namespace Heimdall.Application.Tests.Commands;

public class UpdateSecretCommandHandlerTests
{
    private readonly ISecretRepository _secretRepo = Substitute.For<ISecretRepository>();
    private readonly IVaultRepository _vaultRepo = Substitute.For<IVaultRepository>();
    private readonly IVaultMemberRepository _memberRepo = Substitute.For<IVaultMemberRepository>();
    private readonly IAuditLogRepository _auditRepo = Substitute.For<IAuditLogRepository>();

    private UpdateSecretCommandHandler CreateHandler() => new(_secretRepo, _vaultRepo, _memberRepo, _auditRepo);

    private static VaultMember MakeMember(Guid vaultId, Guid userId, VaultRole role) =>
        new(vaultId, userId, role, "wvek", userId);

    private static Secret MakeSecret(Guid vaultId, Guid createdBy) =>
        new(vaultId, "MY_SECRET", SecretType.KeyValue, createdBy);

    private static SecretVersion MakeVersion(Guid secretId, int versionNumber) =>
        new(secretId, versionNumber, "old-cipher==", "old-iv==", "old-tag==", Guid.NewGuid());

    [Fact]
    public async Task Handle_ValidCommand_CreatesNewVersionWithIncrementedNumber()
    {
        var userId = Guid.NewGuid();
        var vaultId = Guid.NewGuid();
        var secret = MakeSecret(vaultId, userId);
        var member = MakeMember(vaultId, userId, VaultRole.Owner);
        var currentVersion = MakeVersion(secret.Id, 2);

        _memberRepo.GetByVaultAndUserAsync(vaultId, userId, Arg.Any<CancellationToken>()).Returns(member);
        _secretRepo.GetByIdAsync(secret.Id, Arg.Any<CancellationToken>()).Returns(secret);
        _secretRepo.GetLatestVersionAsync(secret.Id, Arg.Any<CancellationToken>()).Returns(currentVersion);

        var command = new UpdateSecretCommand(secret.Id, vaultId, userId, "new-cipher==", "new-iv==", "new-tag==");
        await CreateHandler().Handle(command);

        await _secretRepo.Received(1).AddVersionAsync(
            Arg.Is<SecretVersion>(v => v.VersionNumber == 3 && v.CiphertextBase64 == "new-cipher==" && v.SecretId == secret.Id),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_NoExistingVersions_CreatesVersion1()
    {
        var userId = Guid.NewGuid();
        var vaultId = Guid.NewGuid();
        var secret = MakeSecret(vaultId, userId);
        var member = MakeMember(vaultId, userId, VaultRole.Owner);

        _memberRepo.GetByVaultAndUserAsync(vaultId, userId, Arg.Any<CancellationToken>()).Returns(member);
        _secretRepo.GetByIdAsync(secret.Id, Arg.Any<CancellationToken>()).Returns(secret);
        _secretRepo.GetLatestVersionAsync(secret.Id, Arg.Any<CancellationToken>()).Returns((SecretVersion?)null);

        var command = new UpdateSecretCommand(secret.Id, vaultId, userId, "cipher==", "iv==", "tag==");
        await CreateHandler().Handle(command);

        await _secretRepo.Received(1).AddVersionAsync(
            Arg.Is<SecretVersion>(v => v.VersionNumber == 1),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ReaderRole_ThrowsForbiddenException()
    {
        var userId = Guid.NewGuid();
        var vaultId = Guid.NewGuid();
        var member = MakeMember(vaultId, userId, VaultRole.Reader);
        _memberRepo.GetByVaultAndUserAsync(vaultId, userId, Arg.Any<CancellationToken>()).Returns(member);

        var command = new UpdateSecretCommand(Guid.NewGuid(), vaultId, userId, "c==", "i==", "t==");
        var act = async () => await CreateHandler().Handle(command);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Handle_UserNotMember_ThrowsForbiddenException()
    {
        var userId = Guid.NewGuid();
        var vaultId = Guid.NewGuid();
        _memberRepo.GetByVaultAndUserAsync(vaultId, userId, Arg.Any<CancellationToken>()).Returns((VaultMember?)null);

        var command = new UpdateSecretCommand(Guid.NewGuid(), vaultId, userId, "c==", "i==", "t==");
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

        var command = new UpdateSecretCommand(secretId, vaultId, userId, "c==", "i==", "t==");
        var act = async () => await CreateHandler().Handle(command);

        await act.Should().ThrowAsync<NotFoundException>();
    }
}
