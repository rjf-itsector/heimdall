using FluentAssertions;
using Heimdall.Application.Commands.Vaults;
using Heimdall.Application.Interfaces.Persistence;
using Heimdall.Domain.Entities;
using Heimdall.Domain.Enums;
using Heimdall.Domain.Exceptions;
using NSubstitute;

namespace Heimdall.Application.Tests.Commands;

public class CreateVaultCommandHandlerTests
{
    private readonly IVaultRepository _vaultRepo = Substitute.For<IVaultRepository>();
    private readonly IVaultMemberRepository _memberRepo = Substitute.For<IVaultMemberRepository>();
    private readonly IVaultServerKeyRepository _serverKeyRepo = Substitute.For<IVaultServerKeyRepository>();
    private readonly IUserRepository _userRepo = Substitute.For<IUserRepository>();
    private readonly IUserPublicKeyRepository _userPublicKeyRepo = Substitute.For<IUserPublicKeyRepository>();
    private readonly IAuditLogRepository _auditRepo = Substitute.For<IAuditLogRepository>();

    private CreateVaultCommandHandler CreateHandler() =>
        new(_vaultRepo, _memberRepo, _serverKeyRepo, _userRepo, _userPublicKeyRepo, _auditRepo);

    private static UserPublicKey MakeKey(Guid userId) =>
        new(userId, "test-pem", "RSA-4096-OAEP");

    [Fact]
    public async Task Handle_ValidCommand_CreatesVaultAndAddsOwner()
    {
        var userId = Guid.NewGuid();
        var orgId = Guid.NewGuid();
        _userPublicKeyRepo.GetActiveByUserIdAsync(userId, Arg.Any<CancellationToken>())
            .Returns([MakeKey(userId)]);
        _auditRepo.GetLastSequenceNumberAsync(Arg.Any<CancellationToken>()).Returns(0L);

        var command = new CreateVaultCommand(userId, orgId, "My Vault", "desc", "wvek-server", "wvek-creator");
        var result = await CreateHandler().Handle(command, CancellationToken.None);

        await _vaultRepo.Received(1).AddAsync(
            Arg.Is<Vault>(v => v.Name == "My Vault" && v.OrganisationId == orgId),
            Arg.Any<CancellationToken>());
        await _memberRepo.Received(1).AddAsync(
            Arg.Is<VaultMember>(m => m.UserId == userId && m.Role == VaultRole.Owner && m.WrappedVekBase64 == "wvek-creator"),
            Arg.Any<CancellationToken>());
        result.Name.Should().Be("My Vault");
        result.Members.Should().ContainSingle(m => m.UserId == userId && m.Role == VaultRole.Owner);
    }

    [Fact]
    public async Task Handle_ValidCommand_StoresWrappedVekForServer()
    {
        var userId = Guid.NewGuid();
        var orgId = Guid.NewGuid();
        _userPublicKeyRepo.GetActiveByUserIdAsync(userId, Arg.Any<CancellationToken>())
            .Returns([MakeKey(userId)]);
        _auditRepo.GetLastSequenceNumberAsync(Arg.Any<CancellationToken>()).Returns(0L);

        var command = new CreateVaultCommand(userId, orgId, "Vault", null, "server-wvek-123", "creator-wvek");
        await CreateHandler().Handle(command, CancellationToken.None);

        await _serverKeyRepo.Received(1).AddAsync(
            Arg.Is<VaultServerKey>(k => k.ServerWrappedVekBase64 == "server-wvek-123"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_UserHasNoPublicKey_ThrowsForbiddenException()
    {
        var userId = Guid.NewGuid();
        var orgId = Guid.NewGuid();
        _userPublicKeyRepo.GetActiveByUserIdAsync(userId, Arg.Any<CancellationToken>())
            .Returns(new List<UserPublicKey>());

        var command = new CreateVaultCommand(userId, orgId, "Vault", null, "wvek-server", "wvek-creator");
        var act = async () => await CreateHandler().Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Handle_ValidCommand_AppendsVaultCreatedAuditEntry()
    {
        var userId = Guid.NewGuid();
        var orgId = Guid.NewGuid();
        _userPublicKeyRepo.GetActiveByUserIdAsync(userId, Arg.Any<CancellationToken>())
            .Returns([MakeKey(userId)]);
        _auditRepo.GetLastSequenceNumberAsync(Arg.Any<CancellationToken>()).Returns(5L);

        var command = new CreateVaultCommand(userId, orgId, "Vault", null, "wvek-server", "wvek-creator");
        await CreateHandler().Handle(command, CancellationToken.None);

        await _auditRepo.Received(1).AppendAsync(
            Arg.Is<AuditLogEntry>(e => e.Action == "vault.created" && e.ActorId == userId),
            Arg.Any<CancellationToken>());
    }
}
