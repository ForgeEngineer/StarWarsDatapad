using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using StarWarsDatapad.Infrastructure;
using StarWarsDatapad.Infrastructure.Swapi;

namespace StarWarsDatapad.UnitTests.Infrastructure;

public class SwapiOptionsRegistrationTests
{
    private static ServiceProvider BuildProvider(string? baseUrl)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Swapi:BaseUrl"] = baseUrl })
            .Build();

        return new ServiceCollection().AddInfrastructure(configuration).BuildServiceProvider();
    }

    [Fact]
    public void AddInfrastructure_OnlyBaseUrlConfigured_BindsBaseUrlAndUsesDefaults()
    {
        using var provider = BuildProvider("https://swapi.test/api/");

        var options = provider.GetRequiredService<IOptions<SwapiOptions>>().Value;

        Assert.Equal("https://swapi.test/api/", options.BaseUrl);
        Assert.Equal(10, options.TimeoutSeconds);
        Assert.Equal(360, options.CacheDurationMinutes);
    }

    [Theory]
    [InlineData(null)]                     // missing
    [InlineData("https://swapi.test/api")] // no trailing slash
    [InlineData("not a url/")]             // not absolute
    public void AddInfrastructure_InvalidBaseUrl_FailsValidation(string? baseUrl)
    {
        using var provider = BuildProvider(baseUrl);

        Assert.Throws<OptionsValidationException>(
            () => provider.GetRequiredService<IOptions<SwapiOptions>>().Value);
    }
}
