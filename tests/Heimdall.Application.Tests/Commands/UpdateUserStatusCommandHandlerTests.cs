using FluentAssertions;
using Heimdall.Application.Commands.Admin;
using Heimdall.Application.Interfaces.Persistence;
using Heimdall.Domain.Entities;
using Heimdall.Domain.Exceptions;
using NSubstitute;

namespace Heimdall.Application.Tests.Commands;

public class UpdateUserStatusCommandHandlerTests
{
    private readonly IUserRepository _userRepo = Substitute.For<IUserRepository>();

    private UpdateUserStatusCommandHandler CreateHandler() =>
        new(_userRepo);

    private static User MakeUser(Guid orgId, bool isActive = true) =>
        new(orgId, "user@example.com", "User Name", "sub|test");

    [Fact]
    public async Task Handle_AdminDeactivatesUser_SetsIsActiveFalse()
    {
        var orgId = Guid.NewGuid();
        var adminId = Guid.NewGuid();
        var targetUserId = Guid.NewGuid();

        var admin = MakeUser(orgId);
        var target = MakeUser(orgId);

        _userRepo.GetByIdAsync(adminId, Arg.Any<CancellationToken>()).Returns(admin);
        _userRepo.GetByIdAsync(targetUserId, Arg.Any<CancellationToken>()).Returns(target);

        // Set admin as org admin via reflection
        typeof(User).GetProperty(nameof(User.IsOrgAdmin))!
            .SetValue(admin, true, null);

        var command = new UpdateUserStatusCommand(adminId, orgId, targetUserId, IsActive: false);
        var result = await CreateHandler().Handle(command);

        result.IsActive.Should().BeFalse();
        await _userRepo.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_AdminReactivatesUser_SetsIsActiveTrue()
    {
        var orgId = Guid.NewGuid();
        var adminId = Guid.NewGuid();
        var targetUserId = Guid.NewGuid();

        var admin = MakeUser(orgId);
        typeof(User).GetProperty(nameof(User.IsOrgAdmin))!.SetValue(admin, true, null);

        var target = MakeUser(orgId);
        target.Deactivate();

        _userRepo.GetByIdAsync(adminId, Arg.Any<CancellationToken>()).Returns(admin);
        _userRepo.GetByIdAsync(targetUserId, Arg.Any<CancellationToken>()).Returns(target);

        var command = new UpdateUserStatusCommand(adminId, orgId, targetUserId, IsActive: true);
        var result = await CreateHandler().Handle(command);

        result.IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_AdminModifiesUserInDifferentOrg_ThrowsForbiddenException()
    {
        var adminOrgId = Guid.NewGuid();
        var otherOrgId = Guid.NewGuid();
        var adminId = Guid.NewGuid();
        var targetUserId = Guid.NewGuid();

        var admin = MakeUser(adminOrgId);
        typeof(User).GetProperty(nameof(User.IsOrgAdmin))!.SetValue(admin, true, null);

        var target = MakeUser(otherOrgId);

        _userRepo.GetByIdAsync(adminId, Arg.Any<CancellationToken>()).Returns(admin);
        _userRepo.GetByIdAsync(targetUserId, Arg.Any<CancellationToken>()).Returns(target);

        var command = new UpdateUserStatusCommand(adminId, adminOrgId, targetUserId, IsActive: false);
        var act = async () => await CreateHandler().Handle(command);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Handle_NonAdminDeactivatesUser_ThrowsForbiddenException()
    {
        var orgId = Guid.NewGuid();
        var callerId = Guid.NewGuid();
        var targetUserId = Guid.NewGuid();

        var caller = MakeUser(orgId); // IsOrgAdmin = false by default
        var target = MakeUser(orgId);

        _userRepo.GetByIdAsync(callerId, Arg.Any<CancellationToken>()).Returns(caller);
        _userRepo.GetByIdAsync(targetUserId, Arg.Any<CancellationToken>()).Returns(target);

        var command = new UpdateUserStatusCommand(callerId, orgId, targetUserId, IsActive: false);
        var act = async () => await CreateHandler().Handle(command);

        await act.Should().ThrowAsync<ForbiddenException>();
    }
}
