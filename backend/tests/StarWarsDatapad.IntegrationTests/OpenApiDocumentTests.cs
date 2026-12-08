using System.Net;
using System.Text.Json;

namespace StarWarsDatapad.IntegrationTests;

/// <summary>The OpenAPI document (served in Development, the factory's default) documents every status code.</summary>
public class OpenApiDocumentTests
{
    [Theory]
    [InlineData("/api/characters", new[] { "200", "400", "502" })]
    [InlineData("/api/characters/{id}", new[] { "200", "404", "502" })]
    public async Task CharacterEndpoints_DocumentTheirResponses(string path, string[] expectedStatusCodes)
    {
        await using var factory = new SwapiApiFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/openapi/v1.json");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var responses = json.RootElement
            .GetProperty("paths").GetProperty(path)
            .GetProperty("get").GetProperty("responses");
        var documented = responses.EnumerateObject().Select(r => r.Name).ToHashSet();
        foreach (var status in expectedStatusCodes)
        {
            Assert.Contains(status, documented);
        }
    }
}
