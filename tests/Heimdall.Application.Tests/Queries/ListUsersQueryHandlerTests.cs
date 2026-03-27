using FluentAssertions;
using Heimdall.Application.Interfaces.Persistence;
using Heimdall.Application.Queries.Admin;
using Heimdall.Domain.Entities;
using Heimdall.Domain.Exceptions;
using NSubstitute;

namespace Heimdall.Application.Tests.Queries;

public class ListUsersQueryHandlerTests
{
    private readonly IUserRepository _userRepo = Substitute.For<IUserRepository>();

    private ListUsersQueryHandler CreateHandler() => new(_userRepo);

    private static User MakeUser(Guid orgId, string email = "u@example.com", bool isActive = true)
    {
        var u = new User(orgId, email, "Name", "sub|test");
        if (!isActive) u.Deactivate();
        return u;
    }

    [Fact]
    public async Task Handle_AdminListsUsers_ReturnsOrgUsers()
    {
        var orgId = Guid.NewGuid();
        var adminId = Guid.NewGuid();

        var admin = MakeUser(orgId, "admin@example.com");
        typeof(User).GetProperty(nameof(User.IsOrgAdmin))!.SetValue(admin, true, null);

        var users = new List<User>
        {
            MakeUser(orgId, "a@example.com"),
            MakeUser(orgId, "b@example.com"),
        };

        _userRepo.GetByIdAsync(adminId, Arg.Any<CancellationToken>()).Returns(admin);
        _userRepo.ListByOrganisationIdAsync(orgId, null, 0, 50, Arg.Any<CancellationToken>())
            .Returns((users, 2));

        var result = await CreateHandler().Handle(new ListUsersQuery(adminId, orgId));

        result.Items.Should().HaveCount(2);
        result.TotalCount.Should().Be(2);
    }

    [Fact]
    public async Task Handle_NonAdminLists_ThrowsForbiddenException()
    {
        var orgId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var user = MakeUser(orgId); // IsOrgAdmin = false
        _userRepo.GetByIdAsync(userId, Arg.Any<CancellationToken>()).Returns(user);

        var act = async () => await CreateHandler().Handle(new ListUsersQuery(userId, orgId));

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Handle_WithIsActiveFilter_PassesFilterToRepository()
    {
        var orgId = Guid.NewGuid();
        var adminId = Guid.NewGuid();

        var admin = MakeUser(orgId);
        typeof(User).GetProperty(nameof(User.IsOrgAdmin))!.SetValue(admin, true, null);

        _userRepo.GetByIdAsync(adminId, Arg.Any<CancellationToken>()).Returns(admin);
        _userRepo.ListByOrganisationIdAsync(orgId, true, 0, 50, Arg.Any<CancellationToken>())
            .Returns((new List<User>(), 0));

        var result = await CreateHandler().Handle(new ListUsersQuery(adminId, orgId, IsActive: true));

        await _userRepo.Received(1)
            .ListByOrganisationIdAsync(orgId, true, 0, 50, Arg.Any<CancellationToken>());
    }
}
