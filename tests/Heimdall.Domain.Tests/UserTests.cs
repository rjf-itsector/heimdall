using FluentAssertions;
using Heimdall.Domain.Entities;
using Heimdall.Domain.Exceptions;

namespace Heimdall.Domain.Tests;

public class UserTests
{
    private static User CreateUser() =>
        new(Guid.NewGuid(), "test@example.com", "Test User", "sub|123");

    [Fact]
    public void NewUser_IsActiveByDefault()
    {
        var user = CreateUser();
        user.IsActive.Should().BeTrue();
    }

    [Fact]
    public void Deactivate_SetsIsActiveFalse()
    {
        var user = CreateUser();
        user.Deactivate();
        user.IsActive.Should().BeFalse();
    }

    [Fact]
    public void Deactivate_WhenAlreadyInactive_ThrowsDomainException()
    {
        var user = CreateUser();
        user.Deactivate();

        Action act = () => user.Deactivate();
        act.Should().Throw<DomainException>();
    }
}
