namespace StarWarsDatapad.Application.Swapi;

/// <summary>
/// Reads whole SWAPI collections (swapi.info has no search or pagination, so each call returns every record).
/// Implementations throw <see cref="SwapiUnavailableException"/> when the upstream fails.
/// </summary>
public interface ISwapiClient
{
    Task<IReadOnlyList<SwapiPerson>> GetPeopleAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<SwapiFilm>> GetFilmsAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<SwapiSpecies>> GetSpeciesAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<SwapiPlanet>> GetPlanetsAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<SwapiStarship>> GetStarshipsAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<SwapiVehicle>> GetVehiclesAsync(CancellationToken cancellationToken);
}
