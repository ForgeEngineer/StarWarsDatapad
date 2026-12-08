namespace StarWarsDatapad.Domain.Characters;

/// <summary>A film, and whether the character appears in it.</summary>
public sealed record FilmAppearance(string Title, int EpisodeId, string? ReleaseDate, bool AppearsIn);
