using FluentAssertions;
using Heimdall.Application.Interfaces.Persistence;
using Heimdall.Application.Queries;
using Heimdall.Domain.Entities;
using Heimdall.Domain.Enums;
using Heimdall.Domain.Exceptions;
using NSubstitute;

namespace Heimdall.Application.Tests.Commands;

public class ListSecretsQueryHandlerTests
{
    private readonly ISecretRepository _secretRepo = Substitute.For<ISecretRepository>();
    private readonly IVaultMemberRepository _memberRepo = Substitute.For<IVaultMemberRepository>();

    private ListSecretsQueryHandler CreateHandler() => new(_secretRepo, _memberRepo);

    private static VaultMember MakeMember(Guid vaultId, Guid userId, VaultRole role) =>
        new(vaultId, userId, role, "wvek", userId);

    [Fact]
    public async Task Handle_MemberRequest_ReturnsSecretSummaryList()
    {
        var userId = Guid.NewGuid();
        var vaultId = Guid.NewGuid();
        var member = MakeMember(vaultId, userId, VaultRole.Reader);
        var secrets = new List<Secret>
        {
            new(vaultId, "SECRET_A", SecretType.KeyValue, userId),
            new(vaultId, "SECRET_B", SecretType.KeyValue, userId),
        };

        _memberRepo.GetByVaultAndUserAsync(vaultId, userId, Arg.Any<CancellationToken>()).Returns(member);
        _secretRepo.GetByVaultIdAsync(vaultId, Arg.Any<CancellationToken>()).Returns(secrets);

        var result = await CreateHandler().Handle(new ListSecretsQuery(vaultId, userId));

        result.Should().HaveCount(2);
        result[0].Name.Should().Be("SECRET_A");
        result[1].Name.Should().Be("SECRET_B");
    }

    [Fact]
    public async Task Handle_EmptyVault_ReturnsEmptyList()
    {
        var userId = Guid.NewGuid();
        var vaultId = Guid.NewGuid();
        var member = MakeMember(vaultId, userId, VaultRole.Reader);

        _memberRepo.GetByVaultAndUserAsync(vaultId, userId, Arg.Any<CancellationToken>()).Returns(member);
        _secretRepo.GetByVaultIdAsync(vaultId, Arg.Any<CancellationToken>()).Returns(new List<Secret>());

        var result = await CreateHandler().Handle(new ListSecretsQuery(vaultId, userId));

        result.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_UserNotMember_ThrowsForbiddenException()
    {
        var userId = Guid.NewGuid();
        var vaultId = Guid.NewGuid();
        _memberRepo.GetByVaultAndUserAsync(vaultId, userId, Arg.Any<CancellationToken>()).Returns((VaultMember?)null);

        var act = async () => await CreateHandler().Handle(new ListSecretsQuery(vaultId, userId));

        await act.Should().ThrowAsync<ForbiddenException>();
    }
}
