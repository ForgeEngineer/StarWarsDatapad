using Microsoft.Extensions.DependencyInjection;
using StarWarsDatapad.Application.Characters;

namespace StarWarsDatapad.Application;

public static class DependencyInjection
{
    /// <summary>Registers application-layer services (character services, etc.).</summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<ICharacterService, CharacterService>();

        return services;
    }
}
