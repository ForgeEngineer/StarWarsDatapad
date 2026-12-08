namespace StarWarsDatapad.Domain.Characters;

/// <summary>A planet as shown on a character's details. <c>null</c> values mean unknown or not applicable.</summary>
public sealed record PlanetInfo(
    string Name,
    string? Population,
    string? Terrain,
    string? Climate,
    string? SurfaceWater,
    string? Diameter,
    string? RotationPeriod,
    string? OrbitalPeriod,
    string? Gravity);
