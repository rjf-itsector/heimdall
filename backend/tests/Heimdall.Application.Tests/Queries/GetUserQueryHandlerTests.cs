using FluentAssertions;
using Heimdall.Application.Interfaces.Persistence;
using Heimdall.Application.Queries.Admin;
using Heimdall.Domain.Entities;
using Heimdall.Domain.Exceptions;
using NSubstitute;

namespace Heimdall.Application.Tests.Queries;

public class GetUserQueryHandlerTests
{
    private readonly IUserRepository _userRepo = Substitute.For<IUserRepository>();

    private GetUserQueryHandler CreateHandler() => new(_userRepo);

    private static User MakeUser(Guid orgId, string email = "u@example.com") =>
        new(orgId, email, "User Name", "sub|test");

    [Fact]
    public async Task Handle_AdminGetsUserInSameOrg_ReturnsUserDto()
    {
        var orgId = Guid.NewGuid();
        var adminId = Guid.NewGuid();
        var targetId = Guid.NewGuid();

        var admin = MakeUser(orgId, "admin@example.com");
        typeof(User).GetProperty(nameof(User.IsOrgAdmin))!.SetValue(admin, true, null);
        var target = MakeUser(orgId, "target@example.com");

        _userRepo.GetByIdAsync(adminId, Arg.Any<CancellationToken>()).Returns(admin);
        _userRepo.GetByIdAsync(targetId, Arg.Any<CancellationToken>()).Returns(target);

        var result = await CreateHandler().Handle(new GetUserQuery(adminId, orgId, targetId));

        result.Email.Should().Be("target@example.com");
    }

    [Fact]
    public async Task Handle_TargetUserNotFound_ThrowsNotFoundException()
    {
        var orgId = Guid.NewGuid();
        var adminId = Guid.NewGuid();
        var targetId = Guid.NewGuid();

        var admin = MakeUser(orgId);
        typeof(User).GetProperty(nameof(User.IsOrgAdmin))!.SetValue(admin, true, null);

        _userRepo.GetByIdAsync(adminId, Arg.Any<CancellationToken>()).Returns(admin);
        _userRepo.GetByIdAsync(targetId, Arg.Any<CancellationToken>()).Returns((User?)null);

        var act = async () => await CreateHandler().Handle(new GetUserQuery(adminId, orgId, targetId));

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_UserInDifferentOrg_ThrowsForbiddenException()
    {
        var adminOrgId = Guid.NewGuid();
        var otherOrgId = Guid.NewGuid();
        var adminId = Guid.NewGuid();
        var targetId = Guid.NewGuid();

        var admin = MakeUser(adminOrgId);
        typeof(User).GetProperty(nameof(User.IsOrgAdmin))!.SetValue(admin, true, null);
        var target = MakeUser(otherOrgId);

        _userRepo.GetByIdAsync(adminId, Arg.Any<CancellationToken>()).Returns(admin);
        _userRepo.GetByIdAsync(targetId, Arg.Any<CancellationToken>()).Returns(target);

        var act = async () => await CreateHandler().Handle(new GetUserQuery(adminId, adminOrgId, targetId));

        await act.Should().ThrowAsync<ForbiddenException>();
    }
}
