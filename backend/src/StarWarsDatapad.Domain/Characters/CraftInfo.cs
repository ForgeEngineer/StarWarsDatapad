namespace StarWarsDatapad.Domain.Characters;

/// <summary>
/// A starship or vehicle a character has piloted. <see cref="Class"/> is SWAPI's <c>starship_class</c> or
/// <c>vehicle_class</c>. <c>null</c> values mean unknown or not applicable.
/// </summary>
public sealed record CraftInfo(
    string Name,
    string? Class,
    string? Model,
    string? Manufacturer,
    string? Crew,
    string? Passengers);
