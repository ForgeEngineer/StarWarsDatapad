using Microsoft.Extensions.DependencyInjection;

namespace StarWarsDatapad.Application;

public static class DependencyInjection
{
    /// <summary>Registers application-layer services (character services, etc.).</summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        return services;
    }
}
