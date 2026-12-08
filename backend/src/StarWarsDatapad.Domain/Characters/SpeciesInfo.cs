namespace StarWarsDatapad.Domain.Characters;

/// <summary>A species as shown on a character's details. <c>null</c> values mean unknown or not applicable.</summary>
public sealed record SpeciesInfo(
    string Name,
    string? Classification,
    string? Designation,
    string? AverageHeight,
    string? AverageLifespan,
    string? Language);
