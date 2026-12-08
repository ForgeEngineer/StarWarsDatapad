namespace StarWarsDatapad.Domain.Characters;

/// <summary>A character's physical attributes. Raw SWAPI text; <c>null</c> means unknown or not applicable.</summary>
public sealed record CharacterAttributes(
    string? BirthYear,
    string? Gender,
    string? Height,
    string? Mass,
    string? EyeColor,
    string? HairColor,
    string? SkinColor);
