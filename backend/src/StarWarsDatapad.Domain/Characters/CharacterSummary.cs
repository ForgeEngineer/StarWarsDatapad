namespace StarWarsDatapad.Domain.Characters;

/// <summary>A character as listed in search results. Our own model, independent of SWAPI's shape.</summary>
public sealed record CharacterSummary(int Id, string Name);
