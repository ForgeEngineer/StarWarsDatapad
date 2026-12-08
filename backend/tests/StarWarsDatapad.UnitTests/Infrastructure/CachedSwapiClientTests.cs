using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using NSubstitute;
using StarWarsDatapad.Application.Swapi;
using StarWarsDatapad.Infrastructure.Swapi;

namespace StarWarsDatapad.UnitTests.Infrastructure;

public sealed class CachedSwapiClientTests : IDisposable
{
    private readonly ISwapiClient _inner = Substitute.For<ISwapiClient>();
    private readonly MemoryCache _cache = new(new MemoryCacheOptions());
    private readonly CachedSwapiClient _sut;

    private static readonly IReadOnlyList<SwapiPerson> People = [new SwapiPerson { Name = "Luke Skywalker" }];
    private static readonly IReadOnlyList<SwapiFilm> Films = [new SwapiFilm { Title = "A New Hope", EpisodeId = 4 }];

    public CachedSwapiClientTests()
    {
        var options = Options.Create(new SwapiOptions { BaseUrl = "https://swapi.test/api/", CacheDurationMinutes = 60 });
        _sut = new CachedSwapiClient(_inner, _cache, options);
    }

    public void Dispose() => _cache.Dispose();

    [Fact]
    public async Task GetPeopleAsync_CalledTwice_CallsInnerOnceAndReturnsSameData()
    {
        _inner.GetPeopleAsync(Arg.Any<CancellationToken>()).Returns(People);

        var first = await _sut.GetPeopleAsync(CancellationToken.None);
        var second = await _sut.GetPeopleAsync(CancellationToken.None);

        await _inner.Received(1).GetPeopleAsync(Arg.Any<CancellationToken>());
        Assert.Same(People, first);
        Assert.Same(first, second);
    }

    [Fact]
    public async Task GetFilmsAsync_AfterPeopleCached_FetchesFilmsSeparatelyAndCachesEachCollection()
    {
        _inner.GetPeopleAsync(Arg.Any<CancellationToken>()).Returns(People);
        _inner.GetFilmsAsync(Arg.Any<CancellationToken>()).Returns(Films);

        await _sut.GetPeopleAsync(CancellationToken.None);
        var films = await _sut.GetFilmsAsync(CancellationToken.None);
        await _sut.GetFilmsAsync(CancellationToken.None);
        await _sut.GetPeopleAsync(CancellationToken.None);

        Assert.Same(Films, films);
        await _inner.Received(1).GetPeopleAsync(Arg.Any<CancellationToken>());
        await _inner.Received(1).GetFilmsAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetPeopleAsync_InnerFailsThenSucceeds_DoesNotCacheFailureAndReturnsData()
    {
        _inner.GetPeopleAsync(Arg.Any<CancellationToken>())
            .Returns(
                _ => Task.FromException<IReadOnlyList<SwapiPerson>>(new SwapiUnavailableException("SWAPI is down")),
                _ => Task.FromResult(People));

        await Assert.ThrowsAsync<SwapiUnavailableException>(() => _sut.GetPeopleAsync(CancellationToken.None));
        var people = await _sut.GetPeopleAsync(CancellationToken.None);

        Assert.Same(People, people);
        await _inner.Received(2).GetPeopleAsync(Arg.Any<CancellationToken>());
    }
}
