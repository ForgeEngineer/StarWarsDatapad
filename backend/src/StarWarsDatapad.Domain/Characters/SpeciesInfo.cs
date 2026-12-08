namespace StarWarsDatapad.Domain.Characters;

/// <summary>A species as shown on a character's details. <c>null</c> values mean unknown or not applicable.</summary>
/// <param name="IsAssumed">
/// <c>true</c> when SWAPI gave no species and Human was assumed (SWAPI leaves species empty for humans);
/// <c>false</c> when the species came from the character's own data.
/// </param>
public sealed record SpeciesInfo(
    string Name,
    string? Classification,
    string? Designation,
    string? AverageHeight,
    string? AverageLifespan,
    string? Language,
    bool IsAssumed);
