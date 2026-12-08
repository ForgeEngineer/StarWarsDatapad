using StarWarsDatapad.Application.Swapi;

namespace StarWarsDatapad.UnitTests.Application;

public class SwapiValueTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("unknown")]
    [InlineData("UNKNOWN")]
    [InlineData(" Unknown ")]
    [InlineData("n/a")]
    [InlineData("N/A")]
    public void Normalize_MissingValue_ReturnsNull(string? value)
    {
        var result = SwapiValue.Normalize(value);

        Assert.Null(result);
    }

    [Fact]
    public void Normalize_None_IsKeptAsRealValue()
    {
        var result = SwapiValue.Normalize("none");

        Assert.Equal("none", result);
    }

    [Fact]
    public void Normalize_ValueWithSurroundingWhitespace_ReturnsTrimmedValue()
    {
        var result = SwapiValue.Normalize("  blue ");

        Assert.Equal("blue", result);
    }
}
