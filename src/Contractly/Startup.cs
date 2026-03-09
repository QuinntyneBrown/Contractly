using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Contractly.Services;

namespace Contractly;

/// <summary>
/// Configures dependency injection and application configuration.
/// </summary>
public static class Startup
{
    /// <summary>
    /// Builds the IServiceProvider with all registered services and configuration.
    /// </summary>
    public static IServiceProvider ConfigureServices()
    {
        var configuration = BuildConfiguration();

        var services = new ServiceCollection();

        // Register configuration
        services.AddSingleton<IConfiguration>(configuration);

        // Register services
        services.AddSingleton<IStorageService, JsonStorageService>();
        services.AddSingleton<IJobSearchService, DefaultJobSearchService>();
        services.AddSingleton<IMatchingService, MatchingService>();
        services.AddSingleton<HttpClient>();

        return services.BuildServiceProvider();
    }

    /// <summary>
    /// Builds the IConfiguration from appsettings.json.
    /// </summary>
    public static IConfiguration BuildConfiguration()
    {
        return new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: true, reloadOnChange: false)
            .Build();
    }
}
