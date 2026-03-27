using FluentAssertions;
using Heimdall.Application.Interfaces.Persistence;
using Heimdall.Application.Queries;
using Heimdall.Domain.Entities;
using Heimdall.Domain.Enums;
using Heimdall.Domain.Exceptions;
using NSubstitute;

namespace Heimdall.Application.Tests.Commands;

public class GetSecretVersionQueryHandlerTests
{
    private readonly ISecretRepository _secretRepo = Substitute.For<ISecretRepository>();
    private readonly IVaultMemberRepository _memberRepo = Substitute.For<IVaultMemberRepository>();

    private GetSecretVersionQueryHandler CreateHandler() => new(_secretRepo, _memberRepo);

    private static VaultMember MakeMember(Guid vaultId, Guid userId, VaultRole role) =>
        new(vaultId, userId, role, "wvek", userId);

    private static Secret MakeSecret(Guid vaultId, Guid createdBy) =>
        new(vaultId, "MY_SECRET", SecretType.KeyValue, createdBy);

    private static SecretVersion MakeVersion(Guid secretId, int versionNumber) =>
        new(secretId, versionNumber, $"cipher-v{versionNumber}==", $"iv-v{versionNumber}==", $"tag-v{versionNumber}==", Guid.NewGuid());

    [Fact]
    public async Task Handle_ValidRequest_ReturnsSpecificVersion()
    {
        var userId = Guid.NewGuid();
        var vaultId = Guid.NewGuid();
        var secret = MakeSecret(vaultId, userId);
        var member = MakeMember(vaultId, userId, VaultRole.Reader);
        var version = MakeVersion(secret.Id, 2);

        _memberRepo.GetByVaultAndUserAsync(vaultId, userId, Arg.Any<CancellationToken>()).Returns(member);
        _secretRepo.GetByIdAsync(secret.Id, Arg.Any<CancellationToken>()).Returns(secret);
        _secretRepo.GetVersionByIdAsync(secret.Id, version.Id, Arg.Any<CancellationToken>()).Returns(version);

        var result = await CreateHandler().Handle(new GetSecretVersionQuery(secret.Id, vaultId, userId, version.Id));

        result.Id.Should().Be(version.Id);
        result.VersionNumber.Should().Be(2);
        result.CiphertextBase64.Should().Be("cipher-v2==");
        result.IvBase64.Should().Be("iv-v2==");
        result.TagBase64.Should().Be("tag-v2==");
    }

    [Fact]
    public async Task Handle_UserNotMember_ThrowsForbiddenException()
    {
        var userId = Guid.NewGuid();
        var vaultId = Guid.NewGuid();
        _memberRepo.GetByVaultAndUserAsync(vaultId, userId, Arg.Any<CancellationToken>()).Returns((VaultMember?)null);

        var act = async () => await CreateHandler().Handle(
            new GetSecretVersionQuery(Guid.NewGuid(), vaultId, userId, Guid.NewGuid()));

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Handle_VersionNotFound_ThrowsNotFoundException()
    {
        var userId = Guid.NewGuid();
        var vaultId = Guid.NewGuid();
        var secret = MakeSecret(vaultId, userId);
        var member = MakeMember(vaultId, userId, VaultRole.Reader);
        var missingVersionId = Guid.NewGuid();

        _memberRepo.GetByVaultAndUserAsync(vaultId, userId, Arg.Any<CancellationToken>()).Returns(member);
        _secretRepo.GetByIdAsync(secret.Id, Arg.Any<CancellationToken>()).Returns(secret);
        _secretRepo.GetVersionByIdAsync(secret.Id, missingVersionId, Arg.Any<CancellationToken>()).Returns((SecretVersion?)null);

        var act = async () => await CreateHandler().Handle(
            new GetSecretVersionQuery(secret.Id, vaultId, userId, missingVersionId));

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_SecretNotFound_ThrowsNotFoundException()
    {
        var userId = Guid.NewGuid();
        var vaultId = Guid.NewGuid();
        var secretId = Guid.NewGuid();
        var member = MakeMember(vaultId, userId, VaultRole.Reader);

        _memberRepo.GetByVaultAndUserAsync(vaultId, userId, Arg.Any<CancellationToken>()).Returns(member);
        _secretRepo.GetByIdAsync(secretId, Arg.Any<CancellationToken>()).Returns((Secret?)null);

        var act = async () => await CreateHandler().Handle(
            new GetSecretVersionQuery(secretId, vaultId, userId, Guid.NewGuid()));

        await act.Should().ThrowAsync<NotFoundException>();
    }
}
