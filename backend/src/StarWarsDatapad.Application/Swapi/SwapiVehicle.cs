namespace StarWarsDatapad.Application.Swapi;

/// <summary>A SWAPI <c>vehicles</c> record. Strings are exactly as SWAPI returns them.</summary>
public sealed record SwapiVehicle
{
    public string Name { get; init; } = string.Empty;
    public string Model { get; init; } = string.Empty;
    public string Manufacturer { get; init; } = string.Empty;
    public string VehicleClass { get; init; } = string.Empty;
    public string Crew { get; init; } = string.Empty;
    public string Passengers { get; init; } = string.Empty;
    public string Url { get; init; } = string.Empty;
}
