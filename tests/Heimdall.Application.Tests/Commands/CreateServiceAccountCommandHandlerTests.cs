using FluentAssertions;
using Heimdall.Application.Commands.ServiceAccounts;
using Heimdall.Application.Interfaces.Persistence;
using Heimdall.Application.Services;
using Heimdall.Domain.Entities;
using Heimdall.Domain.Enums;
using Heimdall.Domain.Exceptions;
using NSubstitute;

namespace Heimdall.Application.Tests.Commands;

public class CreateServiceAccountCommandHandlerTests
{
    private readonly IVaultMemberRepository _memberRepo = Substitute.For<IVaultMemberRepository>();
    private readonly IServiceAccountRepository _saRepo = Substitute.For<IServiceAccountRepository>();
    private readonly IApiKeyService _apiKeyService = Substitute.For<IApiKeyService>();
    private readonly IAuditLogRepository _auditRepo = Substitute.For<IAuditLogRepository>();

    private CreateServiceAccountCommandHandler CreateHandler() =>
        new(_memberRepo, _saRepo, _apiKeyService, _auditRepo);

    private static VaultMember MakeMember(Guid vaultId, Guid userId, VaultRole role) =>
        new(vaultId, userId, role, "wvek", userId);

    [Fact]
    public async Task Handle_OwnerCreatesServiceAccount_ReturnsCreatedDtoWithApiKey()
    {
        var vaultId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var orgId = Guid.NewGuid();
        _memberRepo.GetByVaultAndUserAsync(vaultId, userId, Arg.Any<CancellationToken>())
            .Returns(MakeMember(vaultId, userId, VaultRole.Owner));
        _apiKeyService.GenerateApiKey().Returns("hsa_testkey");
        _apiKeyService.HashApiKey("hsa_testkey").Returns("hashed_testkey");
        _auditRepo.GetLastSequenceNumberAsync(Arg.Any<CancellationToken>()).Returns(0L);

        var command = new CreateServiceAccountCommand(vaultId, userId, orgId, "CI Bot", "desc", ServiceAccountType.ReadOnly);
        var result = await CreateHandler().Handle(command);

        result.ApiKey.Should().Be("hsa_testkey");
        result.Name.Should().Be("CI Bot");
        result.Type.Should().Be(ServiceAccountType.ReadOnly);
        result.IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_ManagerCreatesServiceAccount_Succeeds()
    {
        var vaultId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var orgId = Guid.NewGuid();
        _memberRepo.GetByVaultAndUserAsync(vaultId, userId, Arg.Any<CancellationToken>())
            .Returns(MakeMember(vaultId, userId, VaultRole.Manager));
        _apiKeyService.GenerateApiKey().Returns("hsa_key2");
        _apiKeyService.HashApiKey("hsa_key2").Returns("hashed_key2");
        _auditRepo.GetLastSequenceNumberAsync(Arg.Any<CancellationToken>()).Returns(0L);

        var command = new CreateServiceAccountCommand(vaultId, userId, orgId, "Deploy Bot", null, ServiceAccountType.ReadWrite);
        var result = await CreateHandler().Handle(command);

        result.Name.Should().Be("Deploy Bot");
        result.Type.Should().Be(ServiceAccountType.ReadWrite);
    }

    [Fact]
    public async Task Handle_ApiKeyHashIsStoredNotRawKey()
    {
        var vaultId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var orgId = Guid.NewGuid();
        _memberRepo.GetByVaultAndUserAsync(vaultId, userId, Arg.Any<CancellationToken>())
            .Returns(MakeMember(vaultId, userId, VaultRole.Owner));
        _apiKeyService.GenerateApiKey().Returns("hsa_raw");
        _apiKeyService.HashApiKey("hsa_raw").Returns("sha256_hash");
        _auditRepo.GetLastSequenceNumberAsync(Arg.Any<CancellationToken>()).Returns(0L);

        var command = new CreateServiceAccountCommand(vaultId, userId, orgId, "Bot", null, ServiceAccountType.ReadOnly);
        await CreateHandler().Handle(command);

        await _saRepo.Received(1).AddAsync(
            Arg.Is<ServiceAccount>(sa => sa.HashedSecret == "sha256_hash"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ReaderCannotCreateServiceAccount_ThrowsForbiddenException()
    {
        var vaultId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        _memberRepo.GetByVaultAndUserAsync(vaultId, userId, Arg.Any<CancellationToken>())
            .Returns(MakeMember(vaultId, userId, VaultRole.Reader));

        var command = new CreateServiceAccountCommand(vaultId, userId, Guid.NewGuid(), "Bot", null, ServiceAccountType.ReadOnly);
        var act = async () => await CreateHandler().Handle(command);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Handle_NonMemberCannotCreateServiceAccount_ThrowsForbiddenException()
    {
        var vaultId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        _memberRepo.GetByVaultAndUserAsync(vaultId, userId, Arg.Any<CancellationToken>())
            .Returns((VaultMember?)null);

        var command = new CreateServiceAccountCommand(vaultId, userId, Guid.NewGuid(), "Bot", null, ServiceAccountType.ReadOnly);
        var act = async () => await CreateHandler().Handle(command);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Handle_ValidCommand_WritesAuditEntry()
    {
        var vaultId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var orgId = Guid.NewGuid();
        _memberRepo.GetByVaultAndUserAsync(vaultId, userId, Arg.Any<CancellationToken>())
            .Returns(MakeMember(vaultId, userId, VaultRole.Owner));
        _apiKeyService.GenerateApiKey().Returns("hsa_k");
        _apiKeyService.HashApiKey("hsa_k").Returns("h");
        _auditRepo.GetLastSequenceNumberAsync(Arg.Any<CancellationToken>()).Returns(5L);

        var command = new CreateServiceAccountCommand(vaultId, userId, orgId, "Bot", null, ServiceAccountType.ReadOnly);
        await CreateHandler().Handle(command);

        await _auditRepo.Received(1).AppendAsync(
            Arg.Is<AuditLogEntry>(e =>
                e.Action == "service_account.created" &&
                e.VaultId == vaultId &&
                e.ActorId == userId &&
                e.SequenceNumber == 6L),
            Arg.Any<CancellationToken>());
    }
}
