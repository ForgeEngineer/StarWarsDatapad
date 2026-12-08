using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using StarWarsDatapad.Application.Swapi;

namespace StarWarsDatapad.Infrastructure.Swapi;

/// <summary>
/// Caches each SWAPI collection in memory for <see cref="SwapiOptions.CacheDurationMinutes"/> (absolute expiration).
/// Only successful results are cached: a failure propagates and the next call goes upstream again.
/// Concurrent calls on a cold cache may each reach the inner client.
/// </summary>
public sealed class CachedSwapiClient(ISwapiClient inner, IMemoryCache cache, IOptions<SwapiOptions> options) : ISwapiClient
{
    private readonly TimeSpan _cacheDuration = TimeSpan.FromMinutes(options.Value.CacheDurationMinutes);

    public Task<IReadOnlyList<SwapiPerson>> GetPeopleAsync(CancellationToken cancellationToken) =>
        GetOrFetchAsync("swapi:people", inner.GetPeopleAsync, cancellationToken);

    public Task<IReadOnlyList<SwapiFilm>> GetFilmsAsync(CancellationToken cancellationToken) =>
        GetOrFetchAsync("swapi:films", inner.GetFilmsAsync, cancellationToken);

    public Task<IReadOnlyList<SwapiSpecies>> GetSpeciesAsync(CancellationToken cancellationToken) =>
        GetOrFetchAsync("swapi:species", inner.GetSpeciesAsync, cancellationToken);

    public Task<IReadOnlyList<SwapiPlanet>> GetPlanetsAsync(CancellationToken cancellationToken) =>
        GetOrFetchAsync("swapi:planets", inner.GetPlanetsAsync, cancellationToken);

    public Task<IReadOnlyList<SwapiStarship>> GetStarshipsAsync(CancellationToken cancellationToken) =>
        GetOrFetchAsync("swapi:starships", inner.GetStarshipsAsync, cancellationToken);

    public Task<IReadOnlyList<SwapiVehicle>> GetVehiclesAsync(CancellationToken cancellationToken) =>
        GetOrFetchAsync("swapi:vehicles", inner.GetVehiclesAsync, cancellationToken);

    private async Task<IReadOnlyList<T>> GetOrFetchAsync<T>(
        string key,
        Func<CancellationToken, Task<IReadOnlyList<T>>> fetch,
        CancellationToken cancellationToken)
    {
        if (cache.TryGetValue(key, out IReadOnlyList<T>? cached) && cached is not null)
        {
            return cached;
        }

        var items = await fetch(cancellationToken);
        cache.Set(key, items, _cacheDuration);
        return items;
    }
}
