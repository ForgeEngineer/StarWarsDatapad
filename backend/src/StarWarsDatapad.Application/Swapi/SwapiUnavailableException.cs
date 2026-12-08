namespace StarWarsDatapad.Application.Swapi;

/// <summary>
/// The single "upstream failed" signal: SWAPI returned an error status, timed out, was unreachable,
/// or sent a body that could not be read. The API layer maps it to 502 Bad Gateway.
/// </summary>
public sealed class SwapiUnavailableException(string message, Exception? innerException = null)
    : Exception(message, innerException);
