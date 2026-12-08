using System.Globalization;
using StarWarsDatapad.Application.Swapi;
using StarWarsDatapad.Domain.Characters;

namespace StarWarsDatapad.Application.Characters;

/// <summary>
/// Character queries over the cached SWAPI collections. swapi.info has no search, so filtering happens here.
/// This is also the anti-corruption boundary: SWAPI records go in, our domain models come out.
/// </summary>
public sealed class CharacterService(ISwapiClient swapi) : ICharacterService
{
    // "padme" finds "Padmé", "SKY" finds "Skywalker".
    private const CompareOptions NameMatchOptions = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;

    private static readonly CompareInfo Comparer = CultureInfo.InvariantCulture.CompareInfo;

    public async Task<IReadOnlyList<CharacterSummary>> SearchAsync(string? query, CancellationToken cancellationToken)
    {
        // A SwapiUnavailableException is left to propagate: the API layer maps it to 502.
        var people = await swapi.GetPeopleAsync(cancellationToken);
        var term = query?.Trim();

        return people
            .Where(person => string.IsNullOrEmpty(term) || NameContains(person.Name, term))
            .Select(ToSummary)
            .OfType<CharacterSummary>()
            .OrderBy(character => character.Name, StringComparer.InvariantCultureIgnoreCase)
            .ToList();
    }

    private static bool NameContains(string name, string term) =>
        Comparer.IndexOf(name, term, NameMatchOptions) >= 0;

    // People without a parseable id can't be linked to a detail view, so they are skipped rather than failing the list.
    private static CharacterSummary? ToSummary(SwapiPerson person) =>
        SwapiUrl.TryGetId(person.Url, out var id) ? new CharacterSummary(id, person.Name) : null;
}
