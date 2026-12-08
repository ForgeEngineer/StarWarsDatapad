using StarWarsDatapad.Domain.Characters;

namespace StarWarsDatapad.Application.Characters;

public interface ICharacterService
{
    /// <summary>
    /// Returns characters whose name contains <paramref name="query"/> (case- and accent-insensitive),
    /// sorted by name. A null, empty or whitespace query returns every character. Never returns null.
    /// </summary>
    /// <exception cref="Swapi.SwapiUnavailableException">SWAPI could not be read.</exception>
    Task<IReadOnlyList<CharacterSummary>> SearchAsync(string? query, CancellationToken cancellationToken);
}
