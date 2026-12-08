using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using StarWarsDatapad.Application.Swapi;
using StarWarsDatapad.Infrastructure.Swapi;

namespace StarWarsDatapad.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Registers infrastructure services (SWAPI HTTP client, caching).</summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<SwapiOptions>()
            .Bind(configuration.GetSection(SwapiOptions.SectionName))
            .Validate(
                o => Uri.TryCreate(o.BaseUrl, UriKind.Absolute, out _) && o.BaseUrl.EndsWith('/'),
                "Swapi:BaseUrl is required and must be an absolute URL ending with '/'.")
            .Validate(o => o.TimeoutSeconds > 0, "Swapi:TimeoutSeconds must be greater than zero.")
            .Validate(o => o.CacheDurationMinutes > 0, "Swapi:CacheDurationMinutes must be greater than zero.")
            .ValidateOnStart();

        services.AddMemoryCache();

        services.AddHttpClient<SwapiClient>((serviceProvider, client) =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<SwapiOptions>>().Value;
            client.BaseAddress = new Uri(options.BaseUrl);
            client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
        });

        // ISwapiClient is the cache decorator wrapping the typed HTTP client.
        services.AddTransient<ISwapiClient>(serviceProvider => new CachedSwapiClient(
            serviceProvider.GetRequiredService<SwapiClient>(),
            serviceProvider.GetRequiredService<IMemoryCache>(),
            serviceProvider.GetRequiredService<IOptions<SwapiOptions>>()));

        return services;
    }
}
