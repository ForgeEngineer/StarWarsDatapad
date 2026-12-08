namespace StarWarsDatapad.Application.Swapi;

/// <summary>A SWAPI <c>starships</c> record. Strings are exactly as SWAPI returns them.</summary>
public sealed record SwapiStarship
{
    public string Name { get; init; } = string.Empty;
    public string Model { get; init; } = string.Empty;
    public string Manufacturer { get; init; } = string.Empty;
    public string StarshipClass { get; init; } = string.Empty;
    public string Crew { get; init; } = string.Empty;
    public string Passengers { get; init; } = string.Empty;
    public string Url { get; init; } = string.Empty;
}
