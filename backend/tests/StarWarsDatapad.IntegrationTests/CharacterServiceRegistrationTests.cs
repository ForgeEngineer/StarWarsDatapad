using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using StarWarsDatapad.Application.Characters;

namespace StarWarsDatapad.IntegrationTests;

// Resolves services only: nothing here sends a request, so the real SWAPI is never called.
public class CharacterServiceRegistrationTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public void ICharacterService_ResolvedFromScope_IsCharacterService()
    {
        using var scope = factory.Services.CreateScope();

        var service = scope.ServiceProvider.GetRequiredService<ICharacterService>();

        Assert.IsType<CharacterService>(service);
    }
}
