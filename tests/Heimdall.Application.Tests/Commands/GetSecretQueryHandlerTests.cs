using FluentAssertions;
using Heimdall.Application.DTOs;
using Heimdall.Application.Interfaces.Persistence;
using Heimdall.Application.Queries;
using Heimdall.Domain.Entities;
using Heimdall.Domain.Enums;
using Heimdall.Domain.Exceptions;
using NSubstitute;

namespace Heimdall.Application.Tests.Commands;

public class GetSecretQueryHandlerTests
{
    private readonly ISecretRepository _secretRepo = Substitute.For<ISecretRepository>();
    private readonly IVaultMemberRepository _memberRepo = Substitute.For<IVaultMemberRepository>();

    private GetSecretQueryHandler CreateHandler() => new(_secretRepo, _memberRepo);

    private static VaultMember MakeMember(Guid vaultId, Guid userId, VaultRole role) =>
        new(vaultId, userId, role, "wvek", userId);

    private static Secret MakeSecret(Guid vaultId, Guid createdBy) =>
        new(vaultId, "MY_SECRET", SecretType.KeyValue, createdBy);

    private static SecretVersion MakeVersion(Guid secretId, int versionNumber) =>
        new(secretId, versionNumber, "cipher==", "iv==", "tag==", Guid.NewGuid());

    [Fact]
    public async Task Handle_MemberRequest_ReturnsSecretDtoWithLatestVersion()
    {
        var userId = Guid.NewGuid();
        var vaultId = Guid.NewGuid();
        var secret = MakeSecret(vaultId, userId);
        var latestVersion = MakeVersion(secret.Id, 2);
        var member = MakeMember(vaultId, userId, VaultRole.Reader);

        _memberRepo.GetByVaultAndUserAsync(vaultId, userId, Arg.Any<CancellationToken>()).Returns(member);
        _secretRepo.GetByIdAsync(secret.Id, Arg.Any<CancellationToken>()).Returns(secret);
        _secretRepo.GetLatestVersionAsync(secret.Id, Arg.Any<CancellationToken>()).Returns(latestVersion);

        var result = await CreateHandler().Handle(new GetSecretQuery(secret.Id, vaultId, userId));

        result.Should().NotBeNull();
        result.Id.Should().Be(secret.Id);
        result.Name.Should().Be("MY_SECRET");
        result.CiphertextBase64.Should().Be("cipher==");
        result.IvBase64.Should().Be("iv==");
        result.TagBase64.Should().Be("tag==");
    }

    [Fact]
    public async Task Handle_UserNotMember_ThrowsForbiddenException()
    {
        var userId = Guid.NewGuid();
        var vaultId = Guid.NewGuid();
        _memberRepo.GetByVaultAndUserAsync(vaultId, userId, Arg.Any<CancellationToken>()).Returns((VaultMember?)null);

        var act = async () => await CreateHandler().Handle(new GetSecretQuery(Guid.NewGuid(), vaultId, userId));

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

        var act = async () => await CreateHandler().Handle(new GetSecretQuery(secretId, vaultId, userId));

        await act.Should().ThrowAsync<NotFoundException>();
    }
}
