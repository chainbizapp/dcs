using DCS.Domain.Exceptions;
using DCS.Domain.ValueObjects;
using FluentAssertions;

namespace DCS.Domain.Tests.ValueObjects;

public class ConfidentialityLevelTests
{
    [Theory]
    [InlineData("public")]
    [InlineData("internal")]
    [InlineData("confidential")]
    [InlineData("restricted")]
    [InlineData("Public")]
    [InlineData("RESTRICTED")]
    public void From_ValidValue_ReturnsLevel(string value)
    {
        var level = ConfidentialityLevel.From(value);
        level.Should().NotBeNull();
    }

    [Fact]
    public void From_UnknownValue_ThrowsDomainException()
    {
        var act = () => ConfidentialityLevel.From("topsecret");
        act.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData("public",       "restricted", true)]
    [InlineData("internal",     "internal",   true)]
    [InlineData("confidential", "internal",   false)]
    [InlineData("restricted",   "public",     false)]
    public void IsAccessibleTo_ReturnsCorrectResult(string docLevel, string userMaxLevel, bool expected)
    {
        var doc  = ConfidentialityLevel.From(docLevel);
        var user = ConfidentialityLevel.From(userMaxLevel);
        doc.IsAccessibleTo(user).Should().Be(expected);
    }

    [Fact]
    public void Hierarchy_PublicLowestRestrictedHighest()
    {
        ConfidentialityLevel.Public.Rank.Should().BeLessThan(ConfidentialityLevel.Internal.Rank);
        ConfidentialityLevel.Internal.Rank.Should().BeLessThan(ConfidentialityLevel.Confidential.Rank);
        ConfidentialityLevel.Confidential.Rank.Should().BeLessThan(ConfidentialityLevel.Restricted.Rank);
    }
}
