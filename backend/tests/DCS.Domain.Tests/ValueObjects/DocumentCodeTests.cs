using DCS.Domain.Exceptions;
using DCS.Domain.ValueObjects;
using FluentAssertions;

namespace DCS.Domain.Tests.ValueObjects;

public class DocumentCodeTests
{
    [Theory]
    [InlineData("POL-2026-001")]
    [InlineData("SOP_001")]
    [InlineData("ABC123")]
    public void Create_ValidCode_Succeeds(string value)
    {
        var code = new DocumentCode(value);
        code.Value.Should().Be(value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null!)]
    public void Create_EmptyOrWhitespace_ThrowsDomainException(string? value)
    {
        var act = () => new DocumentCode(value!);
        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Create_ExceedsMaxLength_ThrowsDomainException()
    {
        var longCode = new string('A', 101);
        var act = () => new DocumentCode(longCode);
        act.Should().Throw<DomainException>().WithMessage("*100*");
    }

    [Theory]
    [InlineData("has space")]
    [InlineData("has@symbol")]
    [InlineData("has.dot")]
    public void Create_InvalidCharacters_ThrowsDomainException(string value)
    {
        var act = () => new DocumentCode(value);
        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void TwoCodes_SameValue_AreEqual()
    {
        var a = new DocumentCode("POL-001");
        var b = new DocumentCode("POL-001");
        a.Should().Be(b);
        a.GetHashCode().Should().Be(b.GetHashCode());
    }
}
