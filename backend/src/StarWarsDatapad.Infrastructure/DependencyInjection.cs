using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace StarWarsDatapad.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Registers infrastructure services (SWAPI HTTP client, caching).</summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        return services;
    }
}
