namespace StarWarsDatapad.Application.Swapi;

/// <summary>A SWAPI <c>people</c> record. Strings are exactly as SWAPI returns them (including "unknown" and "n/a").</summary>
public sealed record SwapiPerson
{
    public string Name { get; init; } = string.Empty;
    public string Height { get; init; } = string.Empty;
    public string Mass { get; init; } = string.Empty;
    public string HairColor { get; init; } = string.Empty;
    public string SkinColor { get; init; } = string.Empty;
    public string EyeColor { get; init; } = string.Empty;
    public string BirthYear { get; init; } = string.Empty;
    public string Gender { get; init; } = string.Empty;

    /// <summary>URL of the homeworld planet, or <c>null</c> when SWAPI gives none.</summary>
    public string? Homeworld { get; init; }

    // Lists are never null: SWAPI may omit them or send an explicit null.
    public IReadOnlyList<string> Films { get; init => field = value ?? []; } = [];
    public IReadOnlyList<string> Species { get; init => field = value ?? []; } = [];
    public IReadOnlyList<string> Vehicles { get; init => field = value ?? []; } = [];
    public IReadOnlyList<string> Starships { get; init => field = value ?? []; } = [];
    public string Url { get; init; } = string.Empty;
}
