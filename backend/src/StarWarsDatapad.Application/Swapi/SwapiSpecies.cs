namespace StarWarsDatapad.Application.Swapi;

/// <summary>A SWAPI <c>species</c> record. Strings are exactly as SWAPI returns them.</summary>
public sealed record SwapiSpecies
{
    public string Name { get; init; } = string.Empty;
    public string Classification { get; init; } = string.Empty;
    public string Designation { get; init; } = string.Empty;
    public string AverageHeight { get; init; } = string.Empty;
    public string AverageLifespan { get; init; } = string.Empty;
    public string Language { get; init; } = string.Empty;
    public string Url { get; init; } = string.Empty;
}
