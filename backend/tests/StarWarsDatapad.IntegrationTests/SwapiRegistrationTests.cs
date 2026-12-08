using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using StarWarsDatapad.Application.Swapi;
using StarWarsDatapad.Infrastructure.Swapi;

namespace StarWarsDatapad.IntegrationTests;

// Resolves services only: nothing here sends a request, so the real SWAPI is never called.
public class SwapiRegistrationTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public void ISwapiClient_ResolvedFromScope_IsCachedSwapiClient()
    {
        using var scope = factory.Services.CreateScope();

        var client = scope.ServiceProvider.GetRequiredService<ISwapiClient>();

        Assert.IsType<CachedSwapiClient>(client);
    }

    [Fact]
    public void SwapiHttpClient_FromConfiguration_HasBaseAddressAndTimeout()
    {
        var httpClientFactory = factory.Services.GetRequiredService<IHttpClientFactory>();

        using var httpClient = httpClientFactory.CreateClient(nameof(SwapiClient));

        Assert.Equal(new Uri("https://swapi.info/api/"), httpClient.BaseAddress);
        Assert.Equal(TimeSpan.FromSeconds(10), httpClient.Timeout);
    }
}
