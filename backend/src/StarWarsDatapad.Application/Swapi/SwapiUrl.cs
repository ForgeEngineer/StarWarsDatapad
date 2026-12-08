using System.Globalization;

namespace StarWarsDatapad.Application.Swapi;

/// <summary>
/// The one place that turns a SWAPI resource URL (e.g. <c>https://swapi.info/api/people/1</c>) into an id.
/// </summary>
public static class SwapiUrl
{
    /// <summary>
    /// Reads the id from the last non-empty path segment of an absolute URL. A trailing slash is allowed.
    /// Returns <c>false</c> for null, empty, relative or non-numeric URLs, and for ids that are not positive.
    /// </summary>
    public static bool TryGetId(string? url, out int id)
    {
        id = 0;

        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            return false;
        }

        var lastSegment = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries).LastOrDefault();

        return int.TryParse(lastSegment, NumberStyles.None, CultureInfo.InvariantCulture, out id) && id > 0;
    }
}
