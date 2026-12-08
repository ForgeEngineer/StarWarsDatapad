using StarWarsDatapad.Application.Swapi;

namespace StarWarsDatapad.IntegrationTests.Fakes;

/// <summary>The SWAPI collections, so a test can say which one should fail.</summary>
public enum SwapiCollection
{
    People,
    Films,
    Species,
    Planets,
    Starships,
    Vehicles,
}

/// <summary>
/// In-memory <see cref="ISwapiClient"/> with a small, fixed data set. Any collection can be made to throw
/// <see cref="SwapiUnavailableException"/>, which is how a test simulates SWAPI being down. Never touches the network.
/// </summary>
public sealed class FakeSwapiClient : ISwapiClient
{
    /// <summary>The message of every exception this fake throws, so tests can check it is not leaked.</summary>
    public const string FailureMessage = "FAKE-SWAPI-FAILURE: secret upstream detail https://internal.example/people";

    private const string Api = "https://swapi.info/api/";

    private readonly Dictionary<SwapiCollection, Exception> _failing = [];

    public IReadOnlyList<SwapiPerson> People { get; set; } =
    [
        new()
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
            Films = [Api + "films/1", Api + "films/2"],
            Species = [], // As in the real SWAPI: humans have no species listed.
            Starships = [Api + "starships/12"],
            Vehicles = [Api + "vehicles/14"],
            Url = Api + "people/1",
        },
        new()
        {
            Name = "C-3PO",
            Height = "167",
            Mass = "75",
            HairColor = "n/a",
            SkinColor = "gold",
            EyeColor = "yellow",
            BirthYear = "112BBY",
            Gender = "n/a",
            Homeworld = Api + "planets/1",
            Films = [Api + "films/1", Api + "films/2", Api + "films/3"],
            Species = [Api + "species/2"],
            Url = Api + "people/2",
        },
        new()
        {
            Name = "Leia Organa",
            Gender = "female",
            Films = [Api + "films/1"],
            Url = Api + "people/5",
        },
        new()
        {
            Name = "Anakin Skywalker",
            Gender = "male",
            Homeworld = Api + "planets/1",
            Url = Api + "people/11",
        },
    ];

    public IReadOnlyList<SwapiFilm> Films { get; set; } =
    [
        // Deliberately out of episode order: the API sorts them.
        new() { Title = "Return of the Jedi", EpisodeId = 6, ReleaseDate = "1983-05-25", Url = Api + "films/3" },
        new() { Title = "A New Hope", EpisodeId = 4, ReleaseDate = "1977-05-25", Url = Api + "films/1" },
        new() { Title = "The Empire Strikes Back", EpisodeId = 5, ReleaseDate = "1980-05-17", Url = Api + "films/2" },
    ];

    public IReadOnlyList<SwapiSpecies> Species { get; set; } =
    [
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
    ];

    public IReadOnlyList<SwapiPlanet> Planets { get; set; } =
    [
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
            Url = Api + "planets/1",
        },
    ];

    public IReadOnlyList<SwapiStarship> Starships { get; set; } =
    [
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
    ];

    public IReadOnlyList<SwapiVehicle> Vehicles { get; set; } =
    [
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
    ];

    /// <summary>
    /// Makes every read of <paramref name="collection"/> throw <paramref name="exception"/>, by default a
    /// <see cref="SwapiUnavailableException"/> whose message is <see cref="FailureMessage"/>.
    /// </summary>
    public FakeSwapiClient Fail(SwapiCollection collection, Exception? exception = null)
    {
        _failing[collection] = exception
            ?? new SwapiUnavailableException(FailureMessage, new HttpRequestException(FailureMessage));
        return this;
    }

    public Task<IReadOnlyList<SwapiPerson>> GetPeopleAsync(CancellationToken cancellationToken) =>
        Read(SwapiCollection.People, People);

    public Task<IReadOnlyList<SwapiFilm>> GetFilmsAsync(CancellationToken cancellationToken) =>
        Read(SwapiCollection.Films, Films);

    public Task<IReadOnlyList<SwapiSpecies>> GetSpeciesAsync(CancellationToken cancellationToken) =>
        Read(SwapiCollection.Species, Species);

    public Task<IReadOnlyList<SwapiPlanet>> GetPlanetsAsync(CancellationToken cancellationToken) =>
        Read(SwapiCollection.Planets, Planets);

    public Task<IReadOnlyList<SwapiStarship>> GetStarshipsAsync(CancellationToken cancellationToken) =>
        Read(SwapiCollection.Starships, Starships);

    public Task<IReadOnlyList<SwapiVehicle>> GetVehiclesAsync(CancellationToken cancellationToken) =>
        Read(SwapiCollection.Vehicles, Vehicles);

    private Task<IReadOnlyList<T>> Read<T>(SwapiCollection collection, IReadOnlyList<T> data) =>
        _failing.TryGetValue(collection, out var exception)
            ? Task.FromException<IReadOnlyList<T>>(exception)
            : Task.FromResult(data);
}
