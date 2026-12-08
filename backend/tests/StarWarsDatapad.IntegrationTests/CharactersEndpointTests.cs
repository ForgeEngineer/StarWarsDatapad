using System.Net;
using System.Text.Json;
using StarWarsDatapad.IntegrationTests.Fakes;

namespace StarWarsDatapad.IntegrationTests;

/// <summary>The HTTP contract of <c>/api/characters</c>, end to end over a fake SWAPI.</summary>
public class CharactersEndpointTests
{
    private const string ProblemJson = "application/problem+json";

    // ---- GET /api/characters ----

    [Fact]
    public async Task List_NoSearch_Returns200WithAllCharactersSortedByNameInCamelCase()
    {
        await using var factory = new SwapiApiFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/characters");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = await ReadJsonAsync(response);
        var items = json.RootElement.EnumerateArray().ToList();
        Assert.Equal(
            ["Anakin Skywalker", "C-3PO", "Leia Organa", "Luke Skywalker"],
            items.Select(i => i.GetProperty("name").GetString()));
        Assert.Equal([11, 2, 5, 1], items.Select(i => i.GetProperty("id").GetInt32()));
    }

    [Fact]
    public async Task List_SearchSky_ReturnsOnlySkywalkers()
    {
        await using var factory = new SwapiApiFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/characters?search=sky");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = await ReadJsonAsync(response);
        Assert.Equal(
            ["Anakin Skywalker", "Luke Skywalker"],
            json.RootElement.EnumerateArray().Select(i => i.GetProperty("name").GetString()));
    }

    [Fact]
    public async Task List_SearchWithNoMatch_Returns200WithEmptyArray()
    {
        await using var factory = new SwapiApiFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/characters?search=zzz");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = await ReadJsonAsync(response);
        Assert.Equal(JsonValueKind.Array, json.RootElement.ValueKind);
        Assert.Equal(0, json.RootElement.GetArrayLength());
    }

    [Fact]
    public async Task List_SearchLongerThan100Chars_Returns400ValidationProblem()
    {
        await using var factory = new SwapiApiFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/characters?search=" + new string('a', 101));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(ProblemJson, response.Content.Headers.ContentType?.MediaType);
        using var json = await ReadJsonAsync(response);
        Assert.True(json.RootElement.GetProperty("errors").TryGetProperty("search", out _));
    }

    [Fact]
    public async Task List_SearchOfExactly100Chars_Returns200()
    {
        await using var factory = new SwapiApiFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/characters?search=" + new string('a', 100));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    // ---- GET /api/characters/{id} ----

    [Fact]
    public async Task Details_KnownId_Returns200WithComposedDetails()
    {
        await using var factory = new SwapiApiFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/characters/1");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = await ReadJsonAsync(response);
        var root = json.RootElement;
        Assert.Equal(1, root.GetProperty("id").GetInt32());
        Assert.Equal("Luke Skywalker", root.GetProperty("name").GetString());

        var attributes = root.GetProperty("attributes");
        Assert.Equal("19BBY", attributes.GetProperty("birthYear").GetString());
        Assert.Equal("172", attributes.GetProperty("height").GetString());
        Assert.Equal("blue", attributes.GetProperty("eyeColor").GetString());

        // Luke's species list is empty in the fixture, so Human is assumed.
        Assert.Equal("Human", root.GetProperty("species").GetProperty("name").GetString());
        Assert.True(root.GetProperty("species").GetProperty("isAssumed").GetBoolean());
        Assert.Equal("Tatooine", root.GetProperty("homeworld").GetProperty("name").GetString());

        var films = root.GetProperty("films").EnumerateArray().ToList();
        Assert.Equal([4, 5, 6], films.Select(f => f.GetProperty("episodeId").GetInt32()));
        Assert.Equal([true, true, false], films.Select(f => f.GetProperty("appearsIn").GetBoolean()));

        Assert.Equal(["X-wing"], root.GetProperty("starships").EnumerateArray().Select(s => s.GetProperty("name").GetString()));
        Assert.Equal("Starfighter", root.GetProperty("starships")[0].GetProperty("class").GetString());
        Assert.Equal(["Snowspeeder"], root.GetProperty("vehicles").EnumerateArray().Select(v => v.GetProperty("name").GetString()));
        Assert.Equal(0, root.GetProperty("unavailableSections").GetArrayLength());
    }

    [Fact]
    public async Task Details_ExplicitSpecies_IsNotAssumed()
    {
        await using var factory = new SwapiApiFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/characters/2");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = await ReadJsonAsync(response);
        var species = json.RootElement.GetProperty("species");
        Assert.Equal("Droid", species.GetProperty("name").GetString());
        Assert.False(species.GetProperty("isAssumed").GetBoolean());
    }

    [Fact]
    public async Task Details_UnknownId_Returns404ProblemDetails()
    {
        await using var factory = new SwapiApiFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/characters/999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(ProblemJson, response.Content.Headers.ContentType?.MediaType);
        using var json = await ReadJsonAsync(response);
        Assert.Equal("Character not found", json.RootElement.GetProperty("title").GetString());
        Assert.Equal(404, json.RootElement.GetProperty("status").GetInt32());
        Assert.Contains("999", json.RootElement.GetProperty("detail").GetString());
    }

    // ---- SWAPI failures ----

    [Theory]
    [InlineData("/api/characters")]
    [InlineData("/api/characters?search=sky")]
    [InlineData("/api/characters/1")]
    public async Task PeopleCollectionFails_Returns502ProblemDetailsWithoutLeakingTheException(string url)
    {
        await using var factory = new SwapiApiFactory();
        factory.Swapi.Fail(SwapiCollection.People);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(url);

        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        Assert.Equal(ProblemJson, response.Content.Headers.ContentType?.MediaType);
        var body = await response.Content.ReadAsStringAsync();
        using var json = JsonDocument.Parse(body);
        Assert.Equal("Star Wars API is unavailable", json.RootElement.GetProperty("title").GetString());
        Assert.Equal(502, json.RootElement.GetProperty("status").GetInt32());
        Assert.DoesNotContain("FAKE-SWAPI-FAILURE", body);
        Assert.DoesNotContain("internal.example", body);
        Assert.DoesNotContain(nameof(HttpRequestException), body);
        Assert.DoesNotContain("   at ", body); // stack trace frames
    }

    [Fact]
    public async Task PeopleCollectionFails_LogsTheExceptionAtWarning()
    {
        await using var factory = new SwapiApiFactory();
        factory.Swapi.Fail(SwapiCollection.People);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/characters");

        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        var entry = Assert.Single(
            factory.Logs.Entries,
            e => e.Exception is Application.Swapi.SwapiUnavailableException);
        Assert.Equal(Microsoft.Extensions.Logging.LogLevel.Warning, entry.Level);
    }

    [Fact]
    public async Task Details_SpeciesCollectionFails_Returns200WithSpeciesUnavailable()
    {
        await using var factory = new SwapiApiFactory();
        factory.Swapi.Fail(SwapiCollection.Species);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/characters/1");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = await ReadJsonAsync(response);
        var root = json.RootElement;
        Assert.Equal(
            ["species"],
            root.GetProperty("unavailableSections").EnumerateArray().Select(s => s.GetString()));
        Assert.Equal(JsonValueKind.Null, root.GetProperty("species").ValueKind);
        Assert.Equal("Tatooine", root.GetProperty("homeworld").GetProperty("name").GetString());
    }

    [Fact]
    public async Task UnexpectedException_StaysA500ProblemDetails()
    {
        await using var factory = new SwapiApiFactory();
        factory.Swapi.Fail(SwapiCollection.People, new InvalidOperationException("a bug, not an outage"));
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/characters");

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal(ProblemJson, response.Content.Headers.ContentType?.MediaType);
    }

    private static async Task<JsonDocument> ReadJsonAsync(HttpResponseMessage response) =>
        JsonDocument.Parse(await response.Content.ReadAsStringAsync());
}
