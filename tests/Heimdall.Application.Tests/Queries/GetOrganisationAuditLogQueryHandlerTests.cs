using FluentAssertions;
using Heimdall.Application.Interfaces.Persistence;
using Heimdall.Application.Queries;
using Heimdall.Domain.Entities;
using Heimdall.Domain.Enums;
using Heimdall.Domain.Exceptions;
using NSubstitute;

namespace Heimdall.Application.Tests.Queries;

public class GetOrganisationAuditLogQueryHandlerTests
{
    private readonly IUserRepository _userRepo = Substitute.For<IUserRepository>();
    private readonly IAuditLogRepository _auditRepo = Substitute.For<IAuditLogRepository>();

    private GetOrganisationAuditLogQueryHandler CreateHandler() =>
        new(_userRepo, _auditRepo);

    private static User MakeUser(Guid orgId) =>
        new(orgId, "user@example.com", "Test User", "sub|test");

    private static AuditLogEntry MakeEntry(Guid orgId, long seq) =>
        new(seq, orgId, orgId, ActorType.User, "vault.created", "hmac");

    [Fact]
    public async Task Handle_OrgUser_CanListOrgAuditEvents()
    {
        var userId = Guid.NewGuid();
        var orgId = Guid.NewGuid();
        var user = MakeUser(orgId);
        var entries = new[] { MakeEntry(orgId, 1), MakeEntry(orgId, 2) };

        _userRepo.GetByIdAsync(userId, Arg.Any<CancellationToken>()).Returns(user);
        _auditRepo.ListByOrganisationIdAsync(orgId, null, null, null, 0, 50, Arg.Any<CancellationToken>())
            .Returns(((IReadOnlyList<AuditLogEntry>)entries, 2));

        var query = new GetOrganisationAuditLogQuery(orgId, userId);
        var result = await CreateHandler().Handle(query);

        result.Items.Should().HaveCount(2);
        result.TotalCount.Should().Be(2);
    }

    [Fact]
    public async Task Handle_UserFromDifferentOrg_ThrowsForbiddenException()
    {
        var userId = Guid.NewGuid();
        var orgId = Guid.NewGuid();
        var differentOrgId = Guid.NewGuid();
        var user = MakeUser(differentOrgId); // user belongs to a different org

        _userRepo.GetByIdAsync(userId, Arg.Any<CancellationToken>()).Returns(user);

        var query = new GetOrganisationAuditLogQuery(orgId, userId);
        var act = async () => await CreateHandler().Handle(query);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Handle_UserNotFound_ThrowsNotFoundException()
    {
        var userId = Guid.NewGuid();
        var orgId = Guid.NewGuid();

        _userRepo.GetByIdAsync(userId, Arg.Any<CancellationToken>()).Returns((User?)null);

        var query = new GetOrganisationAuditLogQuery(orgId, userId);
        var act = async () => await CreateHandler().Handle(query);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_WithEventTypeFilter_PassesFilterToRepository()
    {
        var userId = Guid.NewGuid();
        var orgId = Guid.NewGuid();
        var user = MakeUser(orgId);
        var eventType = "secret.created";

        _userRepo.GetByIdAsync(userId, Arg.Any<CancellationToken>()).Returns(user);
        _auditRepo.ListByOrganisationIdAsync(orgId, eventType, null, null, 0, 50, Arg.Any<CancellationToken>())
            .Returns(((IReadOnlyList<AuditLogEntry>)[], 0));

        await CreateHandler().Handle(new GetOrganisationAuditLogQuery(orgId, userId, EventType: eventType));

        await _auditRepo.Received(1).ListByOrganisationIdAsync(orgId, eventType, null, null, 0, 50, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_TakeExceeds100_ClampsTo100()
    {
        var userId = Guid.NewGuid();
        var orgId = Guid.NewGuid();
        var user = MakeUser(orgId);

        _userRepo.GetByIdAsync(userId, Arg.Any<CancellationToken>()).Returns(user);
        _auditRepo.ListByOrganisationIdAsync(orgId, null, null, null, 0, 100, Arg.Any<CancellationToken>())
            .Returns(((IReadOnlyList<AuditLogEntry>)[], 0));

        var result = await CreateHandler().Handle(new GetOrganisationAuditLogQuery(orgId, userId, Take: 999));

        result.Take.Should().Be(100);
    }

    [Fact]
    public async Task Handle_EmptyLog_ReturnsEmptyPagedResult()
    {
        var userId = Guid.NewGuid();
        var orgId = Guid.NewGuid();
        var user = MakeUser(orgId);

        _userRepo.GetByIdAsync(userId, Arg.Any<CancellationToken>()).Returns(user);
        _auditRepo.ListByOrganisationIdAsync(orgId, null, null, null, 0, 50, Arg.Any<CancellationToken>())
            .Returns(((IReadOnlyList<AuditLogEntry>)[], 0));

        var result = await CreateHandler().Handle(new GetOrganisationAuditLogQuery(orgId, userId));

        result.Items.Should().BeEmpty();
        result.TotalCount.Should().Be(0);
    }
}
