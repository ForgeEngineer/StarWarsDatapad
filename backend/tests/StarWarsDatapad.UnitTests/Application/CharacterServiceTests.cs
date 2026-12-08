using NSubstitute;
using NSubstitute.ExceptionExtensions;
using StarWarsDatapad.Application.Characters;
using StarWarsDatapad.Application.Swapi;
using StarWarsDatapad.Domain.Characters;

namespace StarWarsDatapad.UnitTests.Application;

public class CharacterServiceTests
{
    private const string PeopleUrl = "https://swapi.info/api/people/";

    // Deliberately not in name order, so sorting is observable.
    private static readonly IReadOnlyList<SwapiPerson> People =
    [
        Person("Luke Skywalker", 1),
        Person("Darth Vader", 4),
        Person("Padmé Amidala", 35),
        Person("Anakin Skywalker", 11),
        Person("C-3PO", 2),
    ];

    private readonly ISwapiClient _swapi = Substitute.For<ISwapiClient>();
    private readonly CharacterService _sut;

    public CharacterServiceTests()
    {
        _swapi.GetPeopleAsync(Arg.Any<CancellationToken>()).Returns(People);
        _sut = new CharacterService(_swapi);
    }

    private static SwapiPerson Person(string name, int id) => new() { Name = name, Url = PeopleUrl + id };

    [Fact]
    public async Task SearchAsync_NullQuery_ReturnsAllCharactersSortedByName()
    {
        var result = await _sut.SearchAsync(null, CancellationToken.None);

        Assert.Equal(
            [
                new CharacterSummary(11, "Anakin Skywalker"),
                new CharacterSummary(2, "C-3PO"),
                new CharacterSummary(4, "Darth Vader"),
                new CharacterSummary(1, "Luke Skywalker"),
                new CharacterSummary(35, "Padmé Amidala"),
            ],
            result);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task SearchAsync_EmptyOrWhitespaceQuery_ReturnsAllCharacters(string query)
    {
        var result = await _sut.SearchAsync(query, CancellationToken.None);

        Assert.Equal(People.Count, result.Count);
    }

    [Fact]
    public async Task SearchAsync_LowercasePartialName_ReturnsCaseInsensitiveMatchesOnly()
    {
        var result = await _sut.SearchAsync("sky", CancellationToken.None);

        Assert.Equal(["Anakin Skywalker", "Luke Skywalker"], result.Select(c => c.Name));
    }

    [Fact]
    public async Task SearchAsync_QueryWithSurroundingWhitespace_IsTrimmed()
    {
        var result = await _sut.SearchAsync("  luke  ", CancellationToken.None);

        var match = Assert.Single(result);
        Assert.Equal("Luke Skywalker", match.Name);
    }

    [Fact]
    public async Task SearchAsync_QueryWithoutAccent_MatchesAccentedName()
    {
        var result = await _sut.SearchAsync("padme", CancellationToken.None);

        var match = Assert.Single(result);
        Assert.Equal("Padmé Amidala", match.Name);
    }

    [Fact]
    public async Task SearchAsync_NoMatch_ReturnsEmptyList()
    {
        var result = await _sut.SearchAsync("Jar Jar", CancellationToken.None);

        Assert.NotNull(result);
        Assert.Empty(result);
    }

    [Fact]
    public async Task SearchAsync_Match_MapsIdFromSwapiUrl()
    {
        var result = await _sut.SearchAsync("vader", CancellationToken.None);

        Assert.Equal(new CharacterSummary(4, "Darth Vader"), Assert.Single(result));
    }

    [Fact]
    public async Task SearchAsync_PersonWithMalformedUrl_IsSkipped()
    {
        _swapi.GetPeopleAsync(Arg.Any<CancellationToken>()).Returns(
            [
                Person("Luke Skywalker", 1),
                new SwapiPerson { Name = "Ghost Record", Url = "not a url" },
                new SwapiPerson { Name = "No Url Record" },
            ]);

        var result = await _sut.SearchAsync(null, CancellationToken.None);

        Assert.Equal([new CharacterSummary(1, "Luke Skywalker")], result);
    }

    [Fact]
    public async Task SearchAsync_SwapiUnavailable_PropagatesSameException()
    {
        var failure = new SwapiUnavailableException("SWAPI is down");
        _swapi.GetPeopleAsync(Arg.Any<CancellationToken>()).ThrowsAsync(failure);

        var thrown = await Assert.ThrowsAsync<SwapiUnavailableException>(
            () => _sut.SearchAsync("luke", CancellationToken.None));

        Assert.Same(failure, thrown);
    }
}
