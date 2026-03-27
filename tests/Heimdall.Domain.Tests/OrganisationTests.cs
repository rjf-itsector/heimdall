using FluentAssertions;
using Heimdall.Domain.Entities;

namespace Heimdall.Domain.Tests;

public class OrganisationTests
{
    [Fact]
    public void Constructor_WithValidName_SetsProperties()
    {
        var org = new Organisation("TestOrg");

        org.Name.Should().Be("TestOrg");
        org.Id.Should().NotBeEmpty();
        org.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
    }

    [Fact]
    public void Constructor_WithEmptyName_Throws()
    {
        Action act = () => { _ = new Organisation(""); };
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Constructor_WithNullName_Throws()
    {
        Action act = () => { _ = new Organisation(null!); };
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Constructor_WithNameOver255Chars_Throws()
    {
        var name = new string('a', 256);
        Action act = () => { _ = new Organisation(name); };
        act.Should().Throw<ArgumentException>();
    }
}
