using System.Net;
using StarWarsDatapad.Application.Swapi;
using StarWarsDatapad.Infrastructure.Swapi;
using StarWarsDatapad.UnitTests.Fakes;

namespace StarWarsDatapad.UnitTests.Infrastructure;

public class SwapiClientTests
{
    private const string BaseUrl = "https://swapi.test/api/";

    private readonly StubHttpMessageHandler _handler = new();

    private SwapiClient CreateClient() =>
        new(new HttpClient(_handler) { BaseAddress = new Uri(BaseUrl) });

    // Shape taken from a live GET https://swapi.info/api/people (plain array, snake_case fields).
    private const string PeopleJson = """
        [
          {
            "name": "Luke Skywalker",
            "height": "172",
            "mass": "77",
            "hair_color": "blond",
            "skin_color": "fair",
            "eye_color": "blue",
            "birth_year": "19BBY",
            "gender": "male",
            "homeworld": "https://swapi.info/api/planets/1",
            "films": ["https://swapi.info/api/films/1", "https://swapi.info/api/films/2"],
            "species": [],
            "vehicles": ["https://swapi.info/api/vehicles/14"],
            "starships": ["https://swapi.info/api/starships/12"],
            "created": "2014-12-09T13:50:51.644000Z",
            "edited": "2014-12-20T21:17:56.891000Z",
            "url": "https://swapi.info/api/people/1"
          }
        ]
        """;

    [Fact]
    public async Task GetPeopleAsync_ValidResponse_RequestsPeoplePathAndMapsSnakeCaseFields()
    {
        _handler.RespondWithJson(PeopleJson);

        var people = await CreateClient().GetPeopleAsync(CancellationToken.None);

        Assert.Equal(new Uri(BaseUrl + "people"), Assert.Single(_handler.RequestedUris));
        var luke = Assert.Single(people);
        Assert.Equal("Luke Skywalker", luke.Name);
        Assert.Equal("172", luke.Height);
        Assert.Equal("77", luke.Mass);
        Assert.Equal("blond", luke.HairColor);
        Assert.Equal("fair", luke.SkinColor);
        Assert.Equal("blue", luke.EyeColor);
        Assert.Equal("19BBY", luke.BirthYear);
        Assert.Equal("male", luke.Gender);
        Assert.Equal("https://swapi.info/api/planets/1", luke.Homeworld);
        Assert.Equal(["https://swapi.info/api/films/1", "https://swapi.info/api/films/2"], luke.Films);
        Assert.Empty(luke.Species);
        Assert.Equal(["https://swapi.info/api/vehicles/14"], luke.Vehicles);
        Assert.Equal(["https://swapi.info/api/starships/12"], luke.Starships);
        Assert.Equal("https://swapi.info/api/people/1", luke.Url);
    }

    [Fact]
    public async Task GetPeopleAsync_PersonWithMissingData_KeepsRawStringsAndReturnsNullHomeworldAndEmptyLists()
    {
        // "films" and "vehicles" are absent, "species" is empty, "starships" is an explicit null.
        _handler.RespondWithJson("""
            [
              {
                "name": "Mystery",
                "height": "unknown",
                "mass": "unknown",
                "hair_color": "n/a",
                "skin_color": "unknown",
                "eye_color": "unknown",
                "birth_year": "unknown",
                "gender": "n/a",
                "homeworld": null,
                "species": [],
                "starships": null,
                "url": "https://swapi.info/api/people/999"
              }
            ]
            """);

        var person = Assert.Single(await CreateClient().GetPeopleAsync(CancellationToken.None));

        Assert.Equal("unknown", person.Height);
        Assert.Equal("n/a", person.HairColor);
        Assert.Null(person.Homeworld);
        Assert.NotNull(person.Films);
        Assert.Empty(person.Films);
        Assert.NotNull(person.Species);
        Assert.Empty(person.Species);
        Assert.NotNull(person.Vehicles);
        Assert.Empty(person.Vehicles);
        Assert.NotNull(person.Starships);
        Assert.Empty(person.Starships);
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.NotFound)]
    public async Task GetPeopleAsync_NonSuccessStatus_ThrowsSwapiUnavailableWithStatusAndPath(HttpStatusCode status)
    {
        _handler.RespondWithStatus(status);

        var ex = await Assert.ThrowsAsync<SwapiUnavailableException>(
            () => CreateClient().GetPeopleAsync(CancellationToken.None));

        Assert.Contains(((int)status).ToString(), ex.Message);
        Assert.Contains("people", ex.Message);
    }

    [Fact]
    public async Task GetPeopleAsync_NetworkError_ThrowsSwapiUnavailableWithInnerException()
    {
        var networkError = new HttpRequestException("Connection refused");
        _handler.Throw(networkError);

        var ex = await Assert.ThrowsAsync<SwapiUnavailableException>(
            () => CreateClient().GetPeopleAsync(CancellationToken.None));

        Assert.Same(networkError, ex.InnerException);
    }

    [Fact]
    public async Task GetPeopleAsync_Timeout_ThrowsSwapiUnavailable()
    {
        // HttpClient.Timeout surfaces as a TaskCanceledException while the caller's token is still live.
        var timeout = new TaskCanceledException("The request was canceled due to the configured HttpClient.Timeout.");
        _handler.Throw(timeout);

        var ex = await Assert.ThrowsAsync<SwapiUnavailableException>(
            () => CreateClient().GetPeopleAsync(CancellationToken.None));

        Assert.Same(timeout, ex.InnerException);
    }

    [Fact]
    public async Task GetPeopleAsync_CallerCancelled_ThrowsOperationCanceledUnwrapped()
    {
        _handler.RespondWithJson(PeopleJson);
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        var ex = await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => CreateClient().GetPeopleAsync(cts.Token));

        Assert.Equal(cts.Token, ex.CancellationToken);
    }

    [Theory]
    [InlineData("""[{"name": "Luke" """)]           // truncated
    [InlineData("""{"count": 82, "results": []}""")] // not an array
    [InlineData("null")]                             // null body
    public async Task GetPeopleAsync_MalformedOrNullBody_ThrowsSwapiUnavailable(string body)
    {
        _handler.RespondWithJson(body);

        await Assert.ThrowsAsync<SwapiUnavailableException>(
            () => CreateClient().GetPeopleAsync(CancellationToken.None));
    }

    [Fact]
    public async Task GetFilmsAsync_ValidResponse_RequestsFilmsPathAndMapsSnakeCaseFields()
    {
        _handler.RespondWithJson("""
            [
              {
                "title": "A New Hope",
                "episode_id": 4,
                "opening_crawl": "It is a period of civil war.",
                "director": "George Lucas",
                "release_date": "1977-05-25",
                "characters": ["https://swapi.info/api/people/1"],
                "url": "https://swapi.info/api/films/1"
              }
            ]
            """);

        var films = await CreateClient().GetFilmsAsync(CancellationToken.None);

        Assert.Equal(new Uri(BaseUrl + "films"), Assert.Single(_handler.RequestedUris));
        var film = Assert.Single(films);
        Assert.Equal("A New Hope", film.Title);
        Assert.Equal(4, film.EpisodeId);
        Assert.Equal("1977-05-25", film.ReleaseDate);
        Assert.Equal("https://swapi.info/api/films/1", film.Url);
    }

    [Fact]
    public async Task GetSpeciesAsync_ValidResponse_RequestsSpeciesPathAndMapsSnakeCaseFields()
    {
        _handler.RespondWithJson("""
            [
              {
                "name": "Droid",
                "classification": "artificial",
                "designation": "sentient",
                "average_height": "n/a",
                "skin_colors": "n/a",
                "average_lifespan": "indefinite",
                "homeworld": null,
                "language": "n/a",
                "url": "https://swapi.info/api/species/2"
              }
            ]
            """);

        var species = await CreateClient().GetSpeciesAsync(CancellationToken.None);

        Assert.Equal(new Uri(BaseUrl + "species"), Assert.Single(_handler.RequestedUris));
        var droid = Assert.Single(species);
        Assert.Equal("Droid", droid.Name);
        Assert.Equal("artificial", droid.Classification);
        Assert.Equal("sentient", droid.Designation);
        Assert.Equal("n/a", droid.AverageHeight);
        Assert.Equal("indefinite", droid.AverageLifespan);
        Assert.Equal("n/a", droid.Language);
        Assert.Equal("https://swapi.info/api/species/2", droid.Url);
    }

    [Fact]
    public async Task GetPlanetsAsync_ValidResponse_RequestsPlanetsPathAndMapsSnakeCaseFields()
    {
        _handler.RespondWithJson("""
            [
              {
                "name": "Tatooine",
                "rotation_period": "23",
                "orbital_period": "304",
                "diameter": "10465",
                "climate": "arid",
                "gravity": "1 standard",
                "terrain": "desert",
                "surface_water": "1",
                "population": "200000",
                "residents": ["https://swapi.info/api/people/1"],
                "url": "https://swapi.info/api/planets/1"
              }
            ]
            """);

        var planets = await CreateClient().GetPlanetsAsync(CancellationToken.None);

        Assert.Equal(new Uri(BaseUrl + "planets"), Assert.Single(_handler.RequestedUris));
        var tatooine = Assert.Single(planets);
        Assert.Equal("Tatooine", tatooine.Name);
        Assert.Equal("200000", tatooine.Population);
        Assert.Equal("desert", tatooine.Terrain);
        Assert.Equal("arid", tatooine.Climate);
        Assert.Equal("1", tatooine.SurfaceWater);
        Assert.Equal("10465", tatooine.Diameter);
        Assert.Equal("23", tatooine.RotationPeriod);
        Assert.Equal("304", tatooine.OrbitalPeriod);
        Assert.Equal("1 standard", tatooine.Gravity);
        Assert.Equal("https://swapi.info/api/planets/1", tatooine.Url);
    }

    [Fact]
    public async Task GetStarshipsAsync_ValidResponse_RequestsStarshipsPathAndMapsSnakeCaseFields()
    {
        _handler.RespondWithJson("""
            [
              {
                "name": "X-wing",
                "model": "T-65 X-wing",
                "manufacturer": "Incom Corporation",
                "cost_in_credits": "149999",
                "crew": "1",
                "passengers": "0",
                "hyperdrive_rating": "1.0",
                "MGLT": "100",
                "starship_class": "Starfighter",
                "url": "https://swapi.info/api/starships/12"
              }
            ]
            """);

        var starships = await CreateClient().GetStarshipsAsync(CancellationToken.None);

        Assert.Equal(new Uri(BaseUrl + "starships"), Assert.Single(_handler.RequestedUris));
        var xwing = Assert.Single(starships);
        Assert.Equal("X-wing", xwing.Name);
        Assert.Equal("T-65 X-wing", xwing.Model);
        Assert.Equal("Incom Corporation", xwing.Manufacturer);
        Assert.Equal("Starfighter", xwing.StarshipClass);
        Assert.Equal("1", xwing.Crew);
        Assert.Equal("0", xwing.Passengers);
        Assert.Equal("https://swapi.info/api/starships/12", xwing.Url);
    }

    [Fact]
    public async Task GetVehiclesAsync_ValidResponse_RequestsVehiclesPathAndMapsSnakeCaseFields()
    {
        _handler.RespondWithJson("""
            [
              {
                "name": "Snowspeeder",
                "model": "t-47 airspeeder",
                "manufacturer": "Incom corporation",
                "crew": "2",
                "passengers": "0",
                "vehicle_class": "airspeeder",
                "url": "https://swapi.info/api/vehicles/14"
              }
            ]
            """);

        var vehicles = await CreateClient().GetVehiclesAsync(CancellationToken.None);

        Assert.Equal(new Uri(BaseUrl + "vehicles"), Assert.Single(_handler.RequestedUris));
        var speeder = Assert.Single(vehicles);
        Assert.Equal("Snowspeeder", speeder.Name);
        Assert.Equal("t-47 airspeeder", speeder.Model);
        Assert.Equal("Incom corporation", speeder.Manufacturer);
        Assert.Equal("airspeeder", speeder.VehicleClass);
        Assert.Equal("2", speeder.Crew);
        Assert.Equal("0", speeder.Passengers);
        Assert.Equal("https://swapi.info/api/vehicles/14", speeder.Url);
    }
}
