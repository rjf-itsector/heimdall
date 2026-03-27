using FluentAssertions;
using Heimdall.Domain.Entities;
using Heimdall.Domain.Enums;

namespace Heimdall.Domain.Tests;

public class VaultMemberTests
{
    private static VaultMember CreateMember(VaultRole role = VaultRole.Owner) =>
        new(Guid.NewGuid(), Guid.NewGuid(), role, "wrappedVekBase64==", Guid.NewGuid());

    [Fact]
    public void Constructor_SetsRoleCorrectly()
    {
        var member = CreateMember(VaultRole.Owner);
        member.Role.Should().Be(VaultRole.Owner);
    }

    [Fact]
    public void UpdateRole_ChangesRole()
    {
        var member = CreateMember(VaultRole.Owner);
        member.UpdateRole(VaultRole.Reader);
        member.Role.Should().Be(VaultRole.Reader);
    }
}
