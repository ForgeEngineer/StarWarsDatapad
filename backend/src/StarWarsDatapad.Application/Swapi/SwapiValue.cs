namespace StarWarsDatapad.Application.Swapi;

/// <summary>
/// The one place that decides whether a raw SWAPI text value is "missing".
/// </summary>
public static class SwapiValue
{
    /// <summary>
    /// Returns <c>null</c> for null, empty or whitespace values and for SWAPI's "unknown" and "n/a"
    /// placeholders (trimmed, case-insensitive). Anything else is returned trimmed. "none" is kept:
    /// it is a real value (e.g. a hair color), not a missing one.
    /// </summary>
    public static string? Normalize(string? value)
    {
        var trimmed = value?.Trim();

        if (string.IsNullOrEmpty(trimmed)
            || trimmed.Equals("unknown", StringComparison.OrdinalIgnoreCase)
            || trimmed.Equals("n/a", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return trimmed;
    }
}
