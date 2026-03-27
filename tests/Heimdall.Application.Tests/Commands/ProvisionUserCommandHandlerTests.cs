using FluentAssertions;
using Heimdall.Application.Commands.Users;
using Heimdall.Application.Interfaces.Persistence;
using Heimdall.Domain.Entities;
using Heimdall.Domain.Exceptions;
using NSubstitute;

namespace Heimdall.Application.Tests.Commands;

public class ProvisionUserCommandHandlerTests
{
    private readonly IUserRepository _userRepo = Substitute.For<IUserRepository>();
    private readonly IOrganisationRepository _orgRepo = Substitute.For<IOrganisationRepository>();

    [Fact]
    public async Task Handle_NewUser_CreatesUserInDatabase()
    {
        var orgId = Guid.NewGuid();
        _userRepo.GetByOidcSubjectAsync(orgId, "sub|123", Arg.Any<CancellationToken>())
            .Returns((User?)null);

        var handler = new ProvisionUserCommandHandler(_userRepo, _orgRepo);
        var command = new ProvisionUserCommand(orgId, "sub|123", "test@example.com", "Test User");

        await handler.Handle(command, CancellationToken.None);

        await _userRepo.Received(1).AddAsync(Arg.Is<User>(u =>
            u.Email == "test@example.com" && u.OidcSubject == "sub|123"),
            Arg.Any<CancellationToken>());
        await _userRepo.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ExistingUser_UpdatesEmailAndDisplayName()
    {
        var orgId = Guid.NewGuid();
        var existingUser = new User(orgId, "old@example.com", "Old Name", "sub|123");
        _userRepo.GetByOidcSubjectAsync(orgId, "sub|123", Arg.Any<CancellationToken>())
            .Returns(existingUser);

        var handler = new ProvisionUserCommandHandler(_userRepo, _orgRepo);
        var command = new ProvisionUserCommand(orgId, "sub|123", "new@example.com", "New Name");

        await handler.Handle(command, CancellationToken.None);

        existingUser.Email.Should().Be("new@example.com");
        existingUser.DisplayName.Should().Be("New Name");
    }

    [Fact]
    public async Task Handle_MissingEmail_ThrowsInvalidClaimException()
    {
        var handler = new ProvisionUserCommandHandler(_userRepo, _orgRepo);
        var command = new ProvisionUserCommand(Guid.NewGuid(), "sub|123", "", "Name");

        await Assert.ThrowsAsync<InvalidClaimException>(() =>
            handler.Handle(command, CancellationToken.None));
    }
}
