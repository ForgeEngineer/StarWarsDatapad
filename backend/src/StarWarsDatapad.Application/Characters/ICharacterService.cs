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

    /// <summary>
    /// Returns the details of the character with SWAPI id <paramref name="id"/>, or <c>null</c> when there is none.
    /// A related collection that fails to load does not fail the call: its section is left empty and listed in
    /// <see cref="CharacterDetails.UnavailableSections"/>.
    /// </summary>
    /// <exception cref="Swapi.SwapiUnavailableException">The people collection could not be read.</exception>
    Task<CharacterDetails?> GetDetailsAsync(int id, CancellationToken cancellationToken);
}
