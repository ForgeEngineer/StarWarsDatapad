namespace StarWarsDatapad.Application.Swapi;

/// <summary>A SWAPI <c>planets</c> record. Strings are exactly as SWAPI returns them.</summary>
public sealed record SwapiPlanet
{
    public string Name { get; init; } = string.Empty;
    public string Population { get; init; } = string.Empty;
    public string Terrain { get; init; } = string.Empty;
    public string Climate { get; init; } = string.Empty;
    public string SurfaceWater { get; init; } = string.Empty;
    public string Diameter { get; init; } = string.Empty;
    public string RotationPeriod { get; init; } = string.Empty;
    public string OrbitalPeriod { get; init; } = string.Empty;
    public string Gravity { get; init; } = string.Empty;
    public string Url { get; init; } = string.Empty;
}
