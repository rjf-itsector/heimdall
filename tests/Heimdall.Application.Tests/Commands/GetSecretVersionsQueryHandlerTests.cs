using FluentAssertions;
using Heimdall.Application.Interfaces.Persistence;
using Heimdall.Application.Queries;
using Heimdall.Domain.Entities;
using Heimdall.Domain.Enums;
using Heimdall.Domain.Exceptions;
using NSubstitute;

namespace Heimdall.Application.Tests.Commands;

public class GetSecretVersionsQueryHandlerTests
{
    private readonly ISecretRepository _secretRepo = Substitute.For<ISecretRepository>();
    private readonly IVaultMemberRepository _memberRepo = Substitute.For<IVaultMemberRepository>();

    private GetSecretVersionsQueryHandler CreateHandler() => new(_secretRepo, _memberRepo);

    private static VaultMember MakeMember(Guid vaultId, Guid userId, VaultRole role) =>
        new(vaultId, userId, role, "wvek", userId);

    private static Secret MakeSecret(Guid vaultId, Guid createdBy) =>
        new(vaultId, "MY_SECRET", SecretType.KeyValue, createdBy);

    private static SecretVersion MakeVersion(Guid secretId, int versionNumber) =>
        new(secretId, versionNumber, $"cipher-v{versionNumber}==", $"iv-v{versionNumber}==", $"tag-v{versionNumber}==", Guid.NewGuid());

    [Fact]
    public async Task Handle_MemberRequest_ReturnsAllVersionsWithEncryptedValues()
    {
        var userId = Guid.NewGuid();
        var vaultId = Guid.NewGuid();
        var secret = MakeSecret(vaultId, userId);
        var member = MakeMember(vaultId, userId, VaultRole.Reader);
        var versions = new List<SecretVersion>
        {
            MakeVersion(secret.Id, 3),
            MakeVersion(secret.Id, 2),
            MakeVersion(secret.Id, 1),
        };

        _memberRepo.GetByVaultAndUserAsync(vaultId, userId, Arg.Any<CancellationToken>()).Returns(member);
        _secretRepo.GetByIdAsync(secret.Id, Arg.Any<CancellationToken>()).Returns(secret);
        _secretRepo.GetVersionsAsync(secret.Id, Arg.Any<CancellationToken>()).Returns(versions);

        var result = await CreateHandler().Handle(new GetSecretVersionsQuery(secret.Id, vaultId, userId));

        result.Should().HaveCount(3);
        result[0].VersionNumber.Should().Be(3);
        result[0].CiphertextBase64.Should().Be("cipher-v3==");
    }

    [Fact]
    public async Task Handle_UserNotMember_ThrowsForbiddenException()
    {
        var userId = Guid.NewGuid();
        var vaultId = Guid.NewGuid();
        _memberRepo.GetByVaultAndUserAsync(vaultId, userId, Arg.Any<CancellationToken>()).Returns((VaultMember?)null);

        var act = async () => await CreateHandler().Handle(new GetSecretVersionsQuery(Guid.NewGuid(), vaultId, userId));

        await act.Should().ThrowAsync<ForbiddenException>();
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

        var act = async () => await CreateHandler().Handle(new GetSecretVersionsQuery(secretId, vaultId, userId));

        await act.Should().ThrowAsync<NotFoundException>();
    }
}
