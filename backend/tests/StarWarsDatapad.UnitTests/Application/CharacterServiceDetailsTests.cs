using NSubstitute;
using NSubstitute.ExceptionExtensions;
using StarWarsDatapad.Application.Characters;
using StarWarsDatapad.Application.Swapi;
using StarWarsDatapad.Domain.Characters;

namespace StarWarsDatapad.UnitTests.Application;

public class CharacterServiceDetailsTests
{
    private const string Api = "https://swapi.info/api/";

    // Luke-like: one species (URL with a trailing slash), a homeworld, 2 of the 3 films, 1 starship, 1 vehicle.
    private static readonly SwapiPerson Luke = new()
    {
        Name = "Luke Skywalker",
        Height = "172",
        Mass = "77",
        HairColor = "blond",
        SkinColor = "fair",
        EyeColor = "blue",
        BirthYear = "19BBY",
        Gender = "male",
        Homeworld = Api + "planets/1",
        Species = [Api + "species/1/"],
        Films = [Api + "films/1", Api + "films/2"],
        Starships = [Api + "starships/12"],
        Vehicles = [Api + "vehicles/14"],
        Url = Api + "people/1",
    };

    private static readonly SwapiPerson Leia = new() { Name = "Leia Organa", Url = Api + "people/5" };

    private static readonly IReadOnlyList<SwapiSpecies> Species =
    [
        new()
        {
            Name = "Droid",
            Classification = "artificial",
            Designation = "sentient",
            AverageHeight = "n/a",
            AverageLifespan = "indefinite",
            Language = "n/a",
            Url = Api + "species/2",
        },
        new()
        {
            Name = "Human",
            Classification = "mammal",
            Designation = "sentient",
            AverageHeight = "180",
            AverageLifespan = "120",
            Language = "Galactic Basic",
            Url = Api + "species/1",
        },
    ];

    private static readonly IReadOnlyList<SwapiPlanet> Planets =
    [
        new() { Name = "Alderaan", Url = Api + "planets/2" },
        new()
        {
            Name = "Tatooine",
            Population = "200000",
            Terrain = "desert",
            Climate = "arid",
            SurfaceWater = "1",
            Diameter = "10465",
            RotationPeriod = "23",
            OrbitalPeriod = "304",
            Gravity = "1 standard",
            Url = Api + "planets/1/",
        },
    ];

    // Deliberately not in episode order, so sorting is observable.
    private static readonly IReadOnlyList<SwapiFilm> Films =
    [
        new() { Title = "The Empire Strikes Back", EpisodeId = 5, ReleaseDate = "1980-05-17", Url = Api + "films/2" },
        new() { Title = "Revenge of the Sith", EpisodeId = 3, ReleaseDate = "2005-05-19", Url = Api + "films/6" },
        new() { Title = "A New Hope", EpisodeId = 4, ReleaseDate = "1977-05-25", Url = Api + "films/1/" },
    ];

    private static readonly IReadOnlyList<SwapiStarship> Starships =
    [
        new() { Name = "Millennium Falcon", StarshipClass = "Light freighter", Url = Api + "starships/10" },
        new()
        {
            Name = "X-wing",
            Model = "T-65 X-wing",
            Manufacturer = "Incom Corporation",
            StarshipClass = "Starfighter",
            Crew = "1",
            Passengers = "0",
            Url = Api + "starships/12",
        },
        new() { Name = "Imperial shuttle", StarshipClass = "Armed government transport", Url = Api + "starships/22" },
    ];

    private static readonly IReadOnlyList<SwapiVehicle> Vehicles =
    [
        new() { Name = "Sand Crawler", VehicleClass = "wheeled", Url = Api + "vehicles/4" },
        new()
        {
            Name = "Snowspeeder",
            Model = "t-47 airspeeder",
            Manufacturer = "Incom corporation",
            VehicleClass = "airspeeder",
            Crew = "2",
            Passengers = "0",
            Url = Api + "vehicles/14",
        },
        new() { Name = "Imperial Speeder Bike", VehicleClass = "speeder", Url = Api + "vehicles/30" },
    ];

    private readonly ISwapiClient _swapi = Substitute.For<ISwapiClient>();
    private readonly CharacterService _sut;

    public CharacterServiceDetailsTests()
    {
        GivenPeople(Luke, Leia);
        _swapi.GetSpeciesAsync(Arg.Any<CancellationToken>()).Returns(Species);
        _swapi.GetPlanetsAsync(Arg.Any<CancellationToken>()).Returns(Planets);
        _swapi.GetFilmsAsync(Arg.Any<CancellationToken>()).Returns(Films);
        _swapi.GetStarshipsAsync(Arg.Any<CancellationToken>()).Returns(Starships);
        _swapi.GetVehiclesAsync(Arg.Any<CancellationToken>()).Returns(Vehicles);
        _sut = new CharacterService(_swapi);
    }

    private void GivenPeople(params SwapiPerson[] people) =>
        _swapi.GetPeopleAsync(Arg.Any<CancellationToken>()).Returns(people);

    private async Task<CharacterDetails> GetExistingAsync(int id)
    {
        var details = await _sut.GetDetailsAsync(id, CancellationToken.None);
        Assert.NotNull(details);
        return details;
    }

    [Fact]
    public async Task GetDetailsAsync_UnknownId_ReturnsNull()
    {
        var details = await _sut.GetDetailsAsync(999, CancellationToken.None);

        Assert.Null(details);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task GetDetailsAsync_NonPositiveId_ReturnsNull(int id)
    {
        var details = await _sut.GetDetailsAsync(id, CancellationToken.None);

        Assert.Null(details);
    }

    [Fact]
    public async Task GetDetailsAsync_KnownId_ReturnsIdNameAndAttributes()
    {
        var details = await GetExistingAsync(1);

        Assert.Equal(1, details.Id);
        Assert.Equal("Luke Skywalker", details.Name);
        Assert.Equal(new CharacterAttributes("19BBY", "male", "172", "77", "blue", "blond", "fair"), details.Attributes);
    }

    [Fact]
    public async Task GetDetailsAsync_UnknownAndNaAttributes_AreNormalizedToNull()
    {
        GivenPeople(new SwapiPerson
        {
            Name = "R2-D2",
            BirthYear = "33BBY",
            Gender = "n/a",
            Height = "96",
            Mass = "unknown",
            EyeColor = "red",
            HairColor = "none",
            SkinColor = " white, blue ",
            Url = Api + "people/3",
        });

        var details = await GetExistingAsync(3);

        Assert.Equal(new CharacterAttributes("33BBY", null, "96", null, "red", "none", "white, blue"), details.Attributes);
    }

    [Fact]
    public async Task GetDetailsAsync_SpeciesUrlWithTrailingSlash_ResolvesSpeciesById()
    {
        var details = await GetExistingAsync(1);

        Assert.Equal(
            new SpeciesInfo("Human", "mammal", "sentient", "180", "120", "Galactic Basic", IsAssumed: false),
            details.Species);
    }

    [Fact]
    public async Task GetDetailsAsync_SpeciesFields_AreNormalized()
    {
        GivenPeople(Luke with { Species = [Api + "species/2"] });

        var details = await GetExistingAsync(1);

        Assert.Equal(
            new SpeciesInfo("Droid", "artificial", "sentient", null, "indefinite", null, IsAssumed: false),
            details.Species);
    }

    [Fact]
    public async Task GetDetailsAsync_EmptySpeciesList_AssumesHuman()
    {
        // SWAPI leaves species empty for humans (Luke, Leia, Han...).
        GivenPeople(Luke with { Species = [] });

        var details = await GetExistingAsync(1);

        Assert.Equal(
            new SpeciesInfo("Human", "mammal", "sentient", "180", "120", "Galactic Basic", IsAssumed: true),
            details.Species);
        Assert.Empty(details.UnavailableSections);
    }

    [Theory]
    [InlineData("human")]
    [InlineData("HUMAN")]
    public async Task GetDetailsAsync_EmptySpeciesList_MatchesHumanCaseInsensitively(string name)
    {
        GivenPeople(Luke with { Species = [] });
        _swapi.GetSpeciesAsync(Arg.Any<CancellationToken>())
            .Returns([new SwapiSpecies { Name = name, Url = Api + "species/1" }]);

        var details = await GetExistingAsync(1);

        Assert.Equal(name, details.Species?.Name);
        Assert.True(details.Species?.IsAssumed);
    }

    [Fact]
    public async Task GetDetailsAsync_EmptySpeciesListAndNoHumanSpecies_SpeciesNull()
    {
        GivenPeople(Luke with { Species = [] });
        _swapi.GetSpeciesAsync(Arg.Any<CancellationToken>()).Returns([Species[0]]); // Droid only

        var details = await GetExistingAsync(1);

        Assert.Null(details.Species);
        Assert.Empty(details.UnavailableSections);
    }

    [Fact]
    public async Task GetDetailsAsync_EmptySpeciesListAndSpeciesFetchFails_SpeciesNullAndUnavailable()
    {
        GivenPeople(Luke with { Species = [] });
        _swapi.GetSpeciesAsync(Arg.Any<CancellationToken>())
            .ThrowsAsync(new SwapiUnavailableException("SWAPI is down"));

        var details = await GetExistingAsync(1);

        Assert.Null(details.Species);
        Assert.Equal(["species"], details.UnavailableSections);
    }

    [Fact]
    public async Task GetDetailsAsync_ExplicitSpecies_IsNotAssumed()
    {
        var details = await GetExistingAsync(1);

        Assert.False(details.Species?.IsAssumed);
    }

    [Fact]
    public async Task GetDetailsAsync_SeveralSpecies_UsesFirst()
    {
        GivenPeople(Luke with { Species = [Api + "species/2", Api + "species/1"] });

        var details = await GetExistingAsync(1);

        Assert.Equal("Droid", details.Species?.Name);
    }

    [Theory]
    [InlineData(Api + "species/99")]
    [InlineData("not a url")]
    public async Task GetDetailsAsync_UnresolvableSpeciesUrl_SpeciesNull(string url)
    {
        GivenPeople(Luke with { Species = [url] });

        var details = await GetExistingAsync(1);

        Assert.Null(details.Species);
        Assert.Empty(details.UnavailableSections);
    }

    [Fact]
    public async Task GetDetailsAsync_Homeworld_ResolvedById()
    {
        var details = await GetExistingAsync(1);

        Assert.Equal(
            new PlanetInfo("Tatooine", "200000", "desert", "arid", "1", "10465", "23", "304", "1 standard"),
            details.Homeworld);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(Api + "planets/99")]
    public async Task GetDetailsAsync_MissingOrUnresolvableHomeworld_HomeworldNull(string? url)
    {
        GivenPeople(Luke with { Homeworld = url });

        var details = await GetExistingAsync(1);

        Assert.Null(details.Homeworld);
        Assert.Empty(details.UnavailableSections);
    }

    [Fact]
    public async Task GetDetailsAsync_Films_ReturnsAllFilmsSortedByEpisodeWithAppearsInFlags()
    {
        var details = await GetExistingAsync(1);

        Assert.Equal(
            [
                new FilmAppearance("Revenge of the Sith", 3, "2005-05-19", AppearsIn: false),
                new FilmAppearance("A New Hope", 4, "1977-05-25", AppearsIn: true),
                new FilmAppearance("The Empire Strikes Back", 5, "1980-05-17", AppearsIn: true),
            ],
            details.Films);
    }

    [Fact]
    public async Task GetDetailsAsync_Starships_OnlyCharactersMapped()
    {
        var details = await GetExistingAsync(1);

        Assert.Equal(
            [new CraftInfo("X-wing", "Starfighter", "T-65 X-wing", "Incom Corporation", "1", "0")],
            details.Starships);
    }

    [Fact]
    public async Task GetDetailsAsync_SeveralStarshipsWithDanglingUrl_SortedByNameAndDanglingSkipped()
    {
        GivenPeople(Luke with
        {
            Starships = [Api + "starships/12", Api + "starships/99", Api + "starships/10/"],
        });

        var details = await GetExistingAsync(1);

        Assert.Equal(["Millennium Falcon", "X-wing"], details.Starships.Select(s => s.Name));
    }

    [Fact]
    public async Task GetDetailsAsync_Vehicles_OnlyCharactersMapped()
    {
        var details = await GetExistingAsync(1);

        Assert.Equal(
            [new CraftInfo("Snowspeeder", "airspeeder", "t-47 airspeeder", "Incom corporation", "2", "0")],
            details.Vehicles);
    }

    [Fact]
    public async Task GetDetailsAsync_SeveralVehiclesWithDanglingUrl_SortedByNameAndDanglingSkipped()
    {
        GivenPeople(Luke with
        {
            Vehicles = [Api + "vehicles/14", "not a url", Api + "vehicles/30/"],
        });

        var details = await GetExistingAsync(1);

        Assert.Equal(["Imperial Speeder Bike", "Snowspeeder"], details.Vehicles.Select(v => v.Name));
    }

    [Fact]
    public async Task GetDetailsAsync_AllRelatedResourcesLoad_NoUnavailableSections()
    {
        var details = await GetExistingAsync(1);

        Assert.Empty(details.UnavailableSections);
    }

    [Theory]
    [InlineData("species")]
    [InlineData("homeworld")]
    [InlineData("films")]
    [InlineData("starships")]
    [InlineData("vehicles")]
    public async Task GetDetailsAsync_OneRelatedFetchFails_ThatSectionUnavailableOthersPopulated(string section)
    {
        var failure = new SwapiUnavailableException("SWAPI is down");
        _ = section switch
        {
            "species" => _swapi.GetSpeciesAsync(Arg.Any<CancellationToken>()).ThrowsAsync(failure),
            "homeworld" => _swapi.GetPlanetsAsync(Arg.Any<CancellationToken>()).ThrowsAsync(failure),
            "films" => _swapi.GetFilmsAsync(Arg.Any<CancellationToken>()).ThrowsAsync(failure),
            "starships" => _swapi.GetStarshipsAsync(Arg.Any<CancellationToken>()).ThrowsAsync(failure),
            "vehicles" => _swapi.GetVehiclesAsync(Arg.Any<CancellationToken>()).ThrowsAsync(failure),
            _ => throw new ArgumentOutOfRangeException(nameof(section)),
        };

        var details = await GetExistingAsync(1);

        Assert.Equal([section], details.UnavailableSections);
        Assert.Equal("Luke Skywalker", details.Name);
        Assert.Equal("19BBY", details.Attributes.BirthYear);
        Assert.Equal(section == "species", details.Species is null);
        Assert.Equal(section == "homeworld", details.Homeworld is null);
        Assert.Equal(section == "films", details.Films.Count == 0);
        Assert.Equal(section == "starships", details.Starships.Count == 0);
        Assert.Equal(section == "vehicles", details.Vehicles.Count == 0);
    }

    [Fact]
    public async Task GetDetailsAsync_SeveralRelatedFetchesFail_AllReportedInFixedOrder()
    {
        var failure = new SwapiUnavailableException("SWAPI is down");
        _swapi.GetVehiclesAsync(Arg.Any<CancellationToken>()).ThrowsAsync(failure);
        _swapi.GetSpeciesAsync(Arg.Any<CancellationToken>()).ThrowsAsync(failure);
        _swapi.GetFilmsAsync(Arg.Any<CancellationToken>()).ThrowsAsync(failure);

        var details = await GetExistingAsync(1);

        Assert.Equal(["species", "films", "vehicles"], details.UnavailableSections);
        Assert.NotNull(details.Homeworld);
        Assert.NotEmpty(details.Starships);
    }

    [Fact]
    public async Task GetDetailsAsync_NothingToResolveAndRelatedFetchesFail_NoSectionReportedUnavailable()
    {
        // Nothing would be shown in these sections anyway, so a failing upstream must not flag them.
        // Species is not among them: an empty species list still loads species to assume Human.
        GivenPeople(Leia);
        var failure = new SwapiUnavailableException("SWAPI is down");
        _swapi.GetPlanetsAsync(Arg.Any<CancellationToken>()).ThrowsAsync(failure);
        _swapi.GetStarshipsAsync(Arg.Any<CancellationToken>()).ThrowsAsync(failure);
        _swapi.GetVehiclesAsync(Arg.Any<CancellationToken>()).ThrowsAsync(failure);

        var details = await GetExistingAsync(5);

        Assert.Empty(details.UnavailableSections);
        Assert.Null(details.Homeworld);
        Assert.Empty(details.Starships);
        Assert.Empty(details.Vehicles);
    }

    [Fact]
    public async Task GetDetailsAsync_PeopleFetchFails_PropagatesSameException()
    {
        var failure = new SwapiUnavailableException("SWAPI is down");
        _swapi.GetPeopleAsync(Arg.Any<CancellationToken>()).ThrowsAsync(failure);

        var thrown = await Assert.ThrowsAsync<SwapiUnavailableException>(
            () => _sut.GetDetailsAsync(1, CancellationToken.None));

        Assert.Same(failure, thrown);
    }
}
