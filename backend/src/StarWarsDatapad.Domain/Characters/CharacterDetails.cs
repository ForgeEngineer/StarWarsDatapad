namespace StarWarsDatapad.Domain.Characters;

/// <summary>
/// Everything the detail view shows about one character. Our own model, independent of SWAPI's shape.
/// </summary>
/// <param name="Species">
/// The character's (first) species; Human with <see cref="SpeciesInfo.IsAssumed"/> when SWAPI gives none; <c>null</c>
/// when it can't be resolved.
/// </param>
/// <param name="Homeworld">The character's homeworld, or <c>null</c> when none is given or it can't be resolved.</param>
/// <param name="Films">Every film, sorted by episode, with <see cref="FilmAppearance.AppearsIn"/> set for the character's.</param>
/// <param name="Starships">The character's starships, sorted by name.</param>
/// <param name="Vehicles">The character's vehicles, sorted by name.</param>
/// <param name="UnavailableSections">
/// Sections whose data could not be loaded from SWAPI (see <see cref="CharacterSections"/>). Those sections are
/// empty or <c>null</c>; the rest of the details are still valid.
/// </param>
public sealed record CharacterDetails(
    int Id,
    string Name,
    CharacterAttributes Attributes,
    SpeciesInfo? Species,
    PlanetInfo? Homeworld,
    IReadOnlyList<FilmAppearance> Films,
    IReadOnlyList<CraftInfo> Starships,
    IReadOnlyList<CraftInfo> Vehicles,
    IReadOnlyList<string> UnavailableSections);
