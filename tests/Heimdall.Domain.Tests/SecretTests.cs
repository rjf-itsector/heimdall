using FluentAssertions;
using Heimdall.Domain.Entities;
using Heimdall.Domain.Enums;

namespace Heimdall.Domain.Tests;

public class SecretTests
{
    private static Secret CreateSecret() =>
        new(Guid.NewGuid(), "my-secret", SecretType.KeyValue, Guid.NewGuid());

    [Fact]
    public void SoftDelete_SetsDeletedAt()
    {
        var secret = CreateSecret();
        secret.SoftDelete();

        secret.DeletedAt.Should().NotBeNull();
        secret.IsDeleted.Should().BeTrue();
    }

    [Fact]
    public void IsDeleted_WhenDeletedAtNull_ReturnsFalse()
    {
        var secret = CreateSecret();
        secret.IsDeleted.Should().BeFalse();
    }
}
