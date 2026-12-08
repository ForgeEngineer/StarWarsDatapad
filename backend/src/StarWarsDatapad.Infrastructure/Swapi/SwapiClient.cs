using System.Net.Http.Json;
using System.Text.Json;
using StarWarsDatapad.Application.Swapi;

namespace StarWarsDatapad.Infrastructure.Swapi;

/// <summary>Typed <see cref="HttpClient"/> over swapi.info. BaseAddress and Timeout are configured at registration.</summary>
public sealed class SwapiClient(HttpClient httpClient) : ISwapiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    };

    public Task<IReadOnlyList<SwapiPerson>> GetPeopleAsync(CancellationToken cancellationToken) =>
        GetCollectionAsync<SwapiPerson>("people", cancellationToken);

    public Task<IReadOnlyList<SwapiFilm>> GetFilmsAsync(CancellationToken cancellationToken) =>
        GetCollectionAsync<SwapiFilm>("films", cancellationToken);

    public Task<IReadOnlyList<SwapiSpecies>> GetSpeciesAsync(CancellationToken cancellationToken) =>
        GetCollectionAsync<SwapiSpecies>("species", cancellationToken);

    public Task<IReadOnlyList<SwapiPlanet>> GetPlanetsAsync(CancellationToken cancellationToken) =>
        GetCollectionAsync<SwapiPlanet>("planets", cancellationToken);

    public Task<IReadOnlyList<SwapiStarship>> GetStarshipsAsync(CancellationToken cancellationToken) =>
        GetCollectionAsync<SwapiStarship>("starships", cancellationToken);

    public Task<IReadOnlyList<SwapiVehicle>> GetVehiclesAsync(CancellationToken cancellationToken) =>
        GetCollectionAsync<SwapiVehicle>("vehicles", cancellationToken);

    private async Task<IReadOnlyList<T>> GetCollectionAsync<T>(string path, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await httpClient.GetAsync(path, HttpCompletionOption.ResponseHeadersRead, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                throw new SwapiUnavailableException(
                    $"SWAPI returned {(int)response.StatusCode} ({response.StatusCode}) for '{path}'.");
            }

            var items = await response.Content.ReadFromJsonAsync<List<T>>(JsonOptions, cancellationToken);
            return items ?? throw new SwapiUnavailableException($"SWAPI returned an empty body for '{path}'.");
        }
        catch (JsonException ex)
        {
            throw new SwapiUnavailableException($"SWAPI returned malformed JSON for '{path}'.", ex);
        }
        catch (HttpRequestException ex)
        {
            throw new SwapiUnavailableException($"SWAPI could not be reached for '{path}'.", ex);
        }
        catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            // Not the caller cancelling, so it is HttpClient.Timeout. Caller cancellation propagates unwrapped.
            throw new SwapiUnavailableException($"SWAPI timed out for '{path}'.", ex);
        }
    }
}
