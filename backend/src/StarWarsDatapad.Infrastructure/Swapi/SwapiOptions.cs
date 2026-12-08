namespace StarWarsDatapad.Infrastructure.Swapi;

/// <summary>Settings bound from the <c>Swapi</c> configuration section.</summary>
public sealed class SwapiOptions
{
    public const string SectionName = "Swapi";

    /// <summary>Absolute base URL of the API. Must end with "/" so relative paths like "people" resolve under it.</summary>
    public string BaseUrl { get; set; } = string.Empty;

    public int TimeoutSeconds { get; set; } = 10;

    public int CacheDurationMinutes { get; set; } = 360;
}
