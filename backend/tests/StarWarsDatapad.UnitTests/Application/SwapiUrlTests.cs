using StarWarsDatapad.Application.Swapi;

namespace StarWarsDatapad.UnitTests.Application;

public class SwapiUrlTests
{
    [Fact]
    public void TryGetId_UrlWithoutTrailingSlash_ReturnsTrueAndId()
    {
        var parsed = SwapiUrl.TryGetId("https://swapi.info/api/people/1", out var id);

        Assert.True(parsed);
        Assert.Equal(1, id);
    }

    [Fact]
    public void TryGetId_UrlWithTrailingSlash_ReturnsTrueAndId()
    {
        var parsed = SwapiUrl.TryGetId("https://swapi.info/api/people/42/", out var id);

        Assert.True(parsed);
        Assert.Equal(42, id);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not a url")]
    [InlineData("people/1")]
    [InlineData("https://swapi.info/api/people/")]
    [InlineData("https://swapi.info/api/people/abc")]
    [InlineData("https://swapi.info/api/people/-3")]
    public void TryGetId_InvalidUrl_ReturnsFalse(string? url)
    {
        var parsed = SwapiUrl.TryGetId(url, out _);

        Assert.False(parsed);
    }
}
