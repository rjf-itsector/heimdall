using FluentAssertions;
using Heimdall.Application.Interfaces.Persistence;
using Heimdall.Application.Queries;
using Heimdall.Domain.Entities;
using Heimdall.Domain.Enums;
using Heimdall.Domain.Exceptions;
using NSubstitute;

namespace Heimdall.Application.Tests.Queries;

public class GetAuditLogQueryHandlerTests
{
    private readonly IVaultRepository _vaultRepo = Substitute.For<IVaultRepository>();
    private readonly IVaultMemberRepository _memberRepo = Substitute.For<IVaultMemberRepository>();
    private readonly IAuditLogRepository _auditRepo = Substitute.For<IAuditLogRepository>();

    private GetAuditLogQueryHandler CreateHandler() =>
        new(_vaultRepo, _memberRepo, _auditRepo);

    private static Vault MakeVault(Guid orgId, Guid createdBy) =>
        new(orgId, "Test Vault", createdBy);

    private static VaultMember MakeMember(Guid vaultId, Guid userId, VaultRole role) =>
        new(vaultId, userId, role, "wvek", userId);

    private static AuditLogEntry MakeEntry(Guid orgId, Guid vaultId, long seq) =>
        new(seq, orgId, orgId, ActorType.User, "vault.created", "hmac", vaultId: vaultId);

    private static void SetupAuditRepo(
        IAuditLogRepository repo, Guid vaultId,
        IReadOnlyList<AuditLogEntry> items, int total,
        string? eventType = null, DateTime? from = null, DateTime? to = null,
        int skip = 0, int take = 50)
    {
        repo.ListByVaultIdAsync(vaultId, eventType, from, to, skip, take, Arg.Any<CancellationToken>())
            .Returns((items, total));
    }

    [Fact]
    public async Task Handle_VaultOwner_ReturnsPagedAuditLog()
    {
        var userId = Guid.NewGuid();
        var orgId = Guid.NewGuid();
        var vaultId = Guid.NewGuid();
        var vault = MakeVault(orgId, userId);
        var member = MakeMember(vaultId, userId, VaultRole.Owner);
        var entries = new[] { MakeEntry(orgId, vaultId, 1) };

        _vaultRepo.GetByIdAsync(vaultId, Arg.Any<CancellationToken>()).Returns(vault);
        _memberRepo.GetByVaultAndUserAsync(vaultId, userId, Arg.Any<CancellationToken>()).Returns(member);
        SetupAuditRepo(_auditRepo, vaultId, entries, 1);

        var query = new GetAuditLogQuery(vaultId, userId, Skip: 0, Take: 50);
        var result = await CreateHandler().Handle(query);

        result.Items.Should().HaveCount(1);
        result.TotalCount.Should().Be(1);
        result.Skip.Should().Be(0);
        result.Take.Should().Be(50);
    }

    [Fact]
    public async Task Handle_VaultManager_CanViewAuditLog()
    {
        var userId = Guid.NewGuid();
        var orgId = Guid.NewGuid();
        var vaultId = Guid.NewGuid();
        var vault = MakeVault(orgId, userId);
        var member = MakeMember(vaultId, userId, VaultRole.Manager);

        _vaultRepo.GetByIdAsync(vaultId, Arg.Any<CancellationToken>()).Returns(vault);
        _memberRepo.GetByVaultAndUserAsync(vaultId, userId, Arg.Any<CancellationToken>()).Returns(member);
        _auditRepo.ListByVaultIdAsync(vaultId, null, null, null, 0, 50, Arg.Any<CancellationToken>())
            .Returns(((IReadOnlyList<AuditLogEntry>)[], 0));

        var result = await CreateHandler().Handle(new GetAuditLogQuery(vaultId, userId));

        result.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_ReturnsEvents_SortedByCreatedAtDescending()
    {
        var userId = Guid.NewGuid();
        var orgId = Guid.NewGuid();
        var vaultId = Guid.NewGuid();
        var vault = MakeVault(orgId, userId);
        var member = MakeMember(vaultId, userId, VaultRole.Owner);
        // The repository already returns sorted; we just verify the result passes through
        var entries = new[]
        {
            MakeEntry(orgId, vaultId, 3),
            MakeEntry(orgId, vaultId, 2),
            MakeEntry(orgId, vaultId, 1),
        };

        _vaultRepo.GetByIdAsync(vaultId, Arg.Any<CancellationToken>()).Returns(vault);
        _memberRepo.GetByVaultAndUserAsync(vaultId, userId, Arg.Any<CancellationToken>()).Returns(member);
        SetupAuditRepo(_auditRepo, vaultId, entries, 3);

        var result = await CreateHandler().Handle(new GetAuditLogQuery(vaultId, userId));

        result.Items.Should().HaveCount(3);
        result.Items[0].SequenceNumber.Should().Be(3);
        result.Items[2].SequenceNumber.Should().Be(1);
    }

    [Fact]
    public async Task Handle_WithEventTypeFilter_PassesFilterToRepository()
    {
        var userId = Guid.NewGuid();
        var orgId = Guid.NewGuid();
        var vaultId = Guid.NewGuid();
        var vault = MakeVault(orgId, userId);
        var member = MakeMember(vaultId, userId, VaultRole.Owner);
        var eventType = "secret.created";
        var filteredEntries = new[] { MakeEntry(orgId, vaultId, 1) };

        _vaultRepo.GetByIdAsync(vaultId, Arg.Any<CancellationToken>()).Returns(vault);
        _memberRepo.GetByVaultAndUserAsync(vaultId, userId, Arg.Any<CancellationToken>()).Returns(member);
        _auditRepo.ListByVaultIdAsync(vaultId, eventType, null, null, 0, 50, Arg.Any<CancellationToken>())
            .Returns(((IReadOnlyList<AuditLogEntry>)filteredEntries, 1));

        var result = await CreateHandler().Handle(new GetAuditLogQuery(vaultId, userId, EventType: eventType));

        result.Items.Should().HaveCount(1);
        await _auditRepo.Received(1).ListByVaultIdAsync(vaultId, eventType, null, null, 0, 50, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WithDateRangeFilter_PassesFilterToRepository()
    {
        var userId = Guid.NewGuid();
        var orgId = Guid.NewGuid();
        var vaultId = Guid.NewGuid();
        var vault = MakeVault(orgId, userId);
        var member = MakeMember(vaultId, userId, VaultRole.Owner);
        var from = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var to = new DateTime(2025, 12, 31, 0, 0, 0, DateTimeKind.Utc);

        _vaultRepo.GetByIdAsync(vaultId, Arg.Any<CancellationToken>()).Returns(vault);
        _memberRepo.GetByVaultAndUserAsync(vaultId, userId, Arg.Any<CancellationToken>()).Returns(member);
        _auditRepo.ListByVaultIdAsync(vaultId, null, from, to, 0, 50, Arg.Any<CancellationToken>())
            .Returns(((IReadOnlyList<AuditLogEntry>)[], 0));

        await CreateHandler().Handle(new GetAuditLogQuery(vaultId, userId, FromDate: from, ToDate: to));

        await _auditRepo.Received(1).ListByVaultIdAsync(vaultId, null, from, to, 0, 50, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_TakeExceeds100_ClampsTo100()
    {
        var userId = Guid.NewGuid();
        var orgId = Guid.NewGuid();
        var vaultId = Guid.NewGuid();
        var vault = MakeVault(orgId, userId);
        var member = MakeMember(vaultId, userId, VaultRole.Owner);

        _vaultRepo.GetByIdAsync(vaultId, Arg.Any<CancellationToken>()).Returns(vault);
        _memberRepo.GetByVaultAndUserAsync(vaultId, userId, Arg.Any<CancellationToken>()).Returns(member);
        _auditRepo.ListByVaultIdAsync(vaultId, null, null, null, 0, 100, Arg.Any<CancellationToken>())
            .Returns(((IReadOnlyList<AuditLogEntry>)[], 0));

        var result = await CreateHandler().Handle(new GetAuditLogQuery(vaultId, userId, Take: 500));

        result.Take.Should().Be(100);
        await _auditRepo.Received(1).ListByVaultIdAsync(vaultId, null, null, null, 0, 100, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WithPagination_PassesSkipTakeToRepository()
    {
        var userId = Guid.NewGuid();
        var orgId = Guid.NewGuid();
        var vaultId = Guid.NewGuid();
        var vault = MakeVault(orgId, userId);
        var member = MakeMember(vaultId, userId, VaultRole.Owner);

        _vaultRepo.GetByIdAsync(vaultId, Arg.Any<CancellationToken>()).Returns(vault);
        _memberRepo.GetByVaultAndUserAsync(vaultId, userId, Arg.Any<CancellationToken>()).Returns(member);
        _auditRepo.ListByVaultIdAsync(vaultId, null, null, null, 10, 5, Arg.Any<CancellationToken>())
            .Returns(((IReadOnlyList<AuditLogEntry>)[], 0));

        await CreateHandler().Handle(new GetAuditLogQuery(vaultId, userId, Skip: 10, Take: 5));

        await _auditRepo.Received(1).ListByVaultIdAsync(vaultId, null, null, null, 10, 5, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_EmptyResults_ReturnsEmptyList()
    {
        var userId = Guid.NewGuid();
        var orgId = Guid.NewGuid();
        var vaultId = Guid.NewGuid();
        var vault = MakeVault(orgId, userId);
        var member = MakeMember(vaultId, userId, VaultRole.Owner);

        _vaultRepo.GetByIdAsync(vaultId, Arg.Any<CancellationToken>()).Returns(vault);
        _memberRepo.GetByVaultAndUserAsync(vaultId, userId, Arg.Any<CancellationToken>()).Returns(member);
        _auditRepo.ListByVaultIdAsync(vaultId, null, null, null, 0, 50, Arg.Any<CancellationToken>())
            .Returns(((IReadOnlyList<AuditLogEntry>)[], 0));

        var result = await CreateHandler().Handle(new GetAuditLogQuery(vaultId, userId));

        result.Items.Should().BeEmpty();
        result.TotalCount.Should().Be(0);
    }

    [Fact]
    public async Task Handle_ReaderRole_ThrowsForbiddenException()
    {
        var userId = Guid.NewGuid();
        var orgId = Guid.NewGuid();
        var vaultId = Guid.NewGuid();
        var vault = MakeVault(orgId, userId);
        var member = MakeMember(vaultId, userId, VaultRole.Reader);

        _vaultRepo.GetByIdAsync(vaultId, Arg.Any<CancellationToken>()).Returns(vault);
        _memberRepo.GetByVaultAndUserAsync(vaultId, userId, Arg.Any<CancellationToken>()).Returns(member);

        var act = async () => await CreateHandler().Handle(new GetAuditLogQuery(vaultId, userId));

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Handle_UserNotMember_ThrowsForbiddenException()
    {
        var userId = Guid.NewGuid();
        var orgId = Guid.NewGuid();
        var vaultId = Guid.NewGuid();
        var vault = MakeVault(orgId, userId);

        _vaultRepo.GetByIdAsync(vaultId, Arg.Any<CancellationToken>()).Returns(vault);
        _memberRepo.GetByVaultAndUserAsync(vaultId, userId, Arg.Any<CancellationToken>()).Returns((VaultMember?)null);

        var act = async () => await CreateHandler().Handle(new GetAuditLogQuery(vaultId, userId));

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Handle_VaultNotFound_ThrowsNotFoundException()
    {
        var userId = Guid.NewGuid();
        var vaultId = Guid.NewGuid();

        _vaultRepo.GetByIdAsync(vaultId, Arg.Any<CancellationToken>()).Returns((Vault?)null);

        var act = async () => await CreateHandler().Handle(new GetAuditLogQuery(vaultId, userId));

        await act.Should().ThrowAsync<NotFoundException>();
    }
}
