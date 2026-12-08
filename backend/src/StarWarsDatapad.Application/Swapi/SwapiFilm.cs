namespace StarWarsDatapad.Application.Swapi;

/// <summary>A SWAPI <c>films</c> record.</summary>
public sealed record SwapiFilm
{
    public string Title { get; init; } = string.Empty;
    public int EpisodeId { get; init; }
    public string ReleaseDate { get; init; } = string.Empty;
    public string Url { get; init; } = string.Empty;
}
