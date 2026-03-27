using FluentAssertions;
using Heimdall.Domain.Entities;
using Heimdall.Domain.Exceptions;

namespace Heimdall.Domain.Tests;

public class VaultTests
{
    private static Vault CreateVault() =>
        new(Guid.NewGuid(), "Test Vault", Guid.NewGuid());

    [Fact]
    public void SoftDelete_SetsDeletedAt()
    {
        var vault = CreateVault();
        vault.SoftDelete();

        vault.DeletedAt.Should().NotBeNull();
        vault.IsDeleted.Should().BeTrue();
    }

    [Fact]
    public void SoftDelete_WhenAlreadyDeleted_ThrowsDomainException()
    {
        var vault = CreateVault();
        vault.SoftDelete();

        Action act = () => vault.SoftDelete();
        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void IsDeleted_WhenDeletedAtNull_ReturnsFalse()
    {
        var vault = CreateVault();
        vault.IsDeleted.Should().BeFalse();
    }
}
