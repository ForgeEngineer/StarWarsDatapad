using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using StarWarsDatapad.Application.Swapi;
using StarWarsDatapad.IntegrationTests.Fakes;

namespace StarWarsDatapad.IntegrationTests;

/// <summary>
/// Runs the real API in memory with <see cref="ISwapiClient"/> replaced by <see cref="Swapi"/>, so requests exercise
/// controllers, services and error handling end to end without calling the real SWAPI.
/// Configure <see cref="Swapi"/> (e.g. <c>Fail(...)</c>) before the first request.
/// </summary>
public sealed class SwapiApiFactory : WebApplicationFactory<Program>
{
    public FakeSwapiClient Swapi { get; } = new();

    /// <summary>Every log entry the app wrote, in addition to the normal providers.</summary>
    public CapturingLoggerProvider Logs { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureLogging(logging => logging.AddProvider(Logs));

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<ISwapiClient>();
            services.AddSingleton<ISwapiClient>(Swapi);
        });
    }
}
