using FluentAssertions;
using Heimdall.Application.Commands.Secrets;
using Heimdall.Application.Interfaces.Persistence;
using Heimdall.Domain.Entities;
using Heimdall.Domain.Enums;
using Heimdall.Domain.Exceptions;
using NSubstitute;

namespace Heimdall.Application.Tests.Commands;

public class CreateSecretCommandHandlerTests
{
    private readonly ISecretRepository _secretRepo = Substitute.For<ISecretRepository>();
    private readonly IVaultRepository _vaultRepo = Substitute.For<IVaultRepository>();
    private readonly IVaultMemberRepository _memberRepo = Substitute.For<IVaultMemberRepository>();
    private readonly IAuditLogRepository _auditRepo = Substitute.For<IAuditLogRepository>();

    private CreateSecretCommandHandler CreateHandler() =>
        new(_secretRepo, _vaultRepo, _memberRepo, _auditRepo);

    private static Vault MakeVault(Guid orgId, Guid createdBy) => new(orgId, "Test Vault", createdBy);

    private static VaultMember MakeMember(Guid vaultId, Guid userId, VaultRole role) =>
        new(vaultId, userId, role, "wvek", userId);

    private static CreateSecretCommand MakeCommand(Guid vaultId, Guid userId) =>
        new(vaultId, userId, "MY_SECRET", SecretType.KeyValue, "cipher==", "iv==", "tag==");

    [Fact]
    public async Task Handle_ValidCommand_CreatesSecretWithVersion1()
    {
        var userId = Guid.NewGuid();
        var vaultId = Guid.NewGuid();
        var vault = MakeVault(Guid.NewGuid(), userId);
        var member = MakeMember(vaultId, userId, VaultRole.Owner);

        _vaultRepo.GetByIdAsync(vaultId, Arg.Any<CancellationToken>()).Returns(vault);
        _memberRepo.GetByVaultAndUserAsync(vaultId, userId, Arg.Any<CancellationToken>()).Returns(member);

        var result = await CreateHandler().Handle(MakeCommand(vaultId, userId));

        await _secretRepo.Received(1).AddAsync(
            Arg.Is<Secret>(s => s.Name == "MY_SECRET" && s.VaultId == vaultId && s.Type == SecretType.KeyValue),
            Arg.Any<CancellationToken>());
        await _secretRepo.Received(1).AddVersionAsync(
            Arg.Is<SecretVersion>(v => v.VersionNumber == 1 && v.CiphertextBase64 == "cipher==" && v.IvBase64 == "iv==" && v.TagBase64 == "tag=="),
            Arg.Any<CancellationToken>());
        result.Name.Should().Be("MY_SECRET");
        result.CiphertextBase64.Should().Be("cipher==");
    }

    [Fact]
    public async Task Handle_VaultNotFound_ThrowsNotFoundException()
    {
        var userId = Guid.NewGuid();
        var vaultId = Guid.NewGuid();
        _vaultRepo.GetByIdAsync(vaultId, Arg.Any<CancellationToken>()).Returns((Vault?)null);

        var act = async () => await CreateHandler().Handle(MakeCommand(vaultId, userId));

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_UserNotMember_ThrowsForbiddenException()
    {
        var userId = Guid.NewGuid();
        var vaultId = Guid.NewGuid();
        var vault = MakeVault(Guid.NewGuid(), Guid.NewGuid());
        _vaultRepo.GetByIdAsync(vaultId, Arg.Any<CancellationToken>()).Returns(vault);
        _memberRepo.GetByVaultAndUserAsync(vaultId, userId, Arg.Any<CancellationToken>()).Returns((VaultMember?)null);

        var act = async () => await CreateHandler().Handle(MakeCommand(vaultId, userId));

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Handle_ReaderRole_ThrowsForbiddenException()
    {
        var userId = Guid.NewGuid();
        var vaultId = Guid.NewGuid();
        var vault = MakeVault(Guid.NewGuid(), Guid.NewGuid());
        var member = MakeMember(vaultId, userId, VaultRole.Reader);
        _vaultRepo.GetByIdAsync(vaultId, Arg.Any<CancellationToken>()).Returns(vault);
        _memberRepo.GetByVaultAndUserAsync(vaultId, userId, Arg.Any<CancellationToken>()).Returns(member);

        var act = async () => await CreateHandler().Handle(MakeCommand(vaultId, userId));

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Handle_ManagerRole_CreatesSecret()
    {
        var userId = Guid.NewGuid();
        var vaultId = Guid.NewGuid();
        var vault = MakeVault(Guid.NewGuid(), Guid.NewGuid());
        var member = MakeMember(vaultId, userId, VaultRole.Manager);
        _vaultRepo.GetByIdAsync(vaultId, Arg.Any<CancellationToken>()).Returns(vault);
        _memberRepo.GetByVaultAndUserAsync(vaultId, userId, Arg.Any<CancellationToken>()).Returns(member);

        var result = await CreateHandler().Handle(MakeCommand(vaultId, userId));

        result.Should().NotBeNull();
    }

    [Fact]
    public async Task Handle_DuplicateName_ThrowsConflictException()
    {
        var userId = Guid.NewGuid();
        var vaultId = Guid.NewGuid();
        var vault = MakeVault(Guid.NewGuid(), userId);
        var member = MakeMember(vaultId, userId, VaultRole.Owner);
        var existingSecret = new Secret(vaultId, "MY_SECRET", SecretType.KeyValue, userId);

        _vaultRepo.GetByIdAsync(vaultId, Arg.Any<CancellationToken>()).Returns(vault);
        _memberRepo.GetByVaultAndUserAsync(vaultId, userId, Arg.Any<CancellationToken>()).Returns(member);
        _secretRepo.GetByNameAsync(vaultId, "MY_SECRET", Arg.Any<CancellationToken>()).Returns(existingSecret);

        var act = async () => await CreateHandler().Handle(MakeCommand(vaultId, userId));

        await act.Should().ThrowAsync<ConflictException>();
    }
}
