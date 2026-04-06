using DCS.Domain.Exceptions;
using DCS.Domain.ValueObjects;
using FluentAssertions;

namespace DCS.Domain.Tests.ValueObjects;

public class VersionNumberTests
{
    [Fact]
    public void Initial_IsV1_0()
    {
        var v = VersionNumber.Initial;
        v.Major.Should().Be(1);
        v.Minor.Should().Be(0);
        v.ToString().Should().Be("1.0");
    }

    [Fact]
    public void IncrementMinor_IncrementsMinorOnly()
    {
        var v = new VersionNumber(1, 2);
        var next = v.IncrementMinor();
        next.Major.Should().Be(1);
        next.Minor.Should().Be(3);
    }

    [Fact]
    public void IncrementMajor_ResetsMinorToZero()
    {
        var v = new VersionNumber(1, 3);
        var next = v.IncrementMajor();
        next.Major.Should().Be(2);
        next.Minor.Should().Be(0);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(-1, 1)]
    public void Create_InvalidMajor_ThrowsDomainException(int major, int minor)
    {
        var act = () => new VersionNumber(major, minor);
        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Create_NegativeMinor_ThrowsDomainException()
    {
        var act = () => new VersionNumber(1, -1);
        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Comparison_OrdersCorrectly()
    {
        var v1_0 = new VersionNumber(1, 0);
        var v1_1 = new VersionNumber(1, 1);
        var v2_0 = new VersionNumber(2, 0);

        (v1_0 < v1_1).Should().BeTrue();
        (v1_1 < v2_0).Should().BeTrue();
        (v2_0 > v1_1).Should().BeTrue();
    }
}
