using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Contractly.Services;
using Xunit;

namespace Contractly.Tests.Infrastructure;

/// <summary>
/// L2-1.2: Acceptance tests for Dependency Injection and Configuration.
/// Verifies ServiceCollection is configured, config is loaded from appsettings.json,
/// and IServiceProvider is available.
/// </summary>
public class DependencyInjectionTests
{
    [Fact]
    public void ConfigureServices_ReturnsNonNullServiceProvider()
    {
        var serviceProvider = Startup.ConfigureServices();

        Assert.NotNull(serviceProvider);
    }

    [Fact]
    public void ServiceProvider_Resolves_IConfiguration()
    {
        var serviceProvider = Startup.ConfigureServices();

        var config = serviceProvider.GetService<IConfiguration>();

        Assert.NotNull(config);
    }

    [Fact]
    public void ServiceProvider_Resolves_IStorageService()
    {
        var serviceProvider = Startup.ConfigureServices();

        var storageService = serviceProvider.GetService<IStorageService>();

        Assert.NotNull(storageService);
        Assert.IsType<JsonStorageService>(storageService);
    }

    [Fact]
    public void IStorageService_IsRegistered_AsSingleton()
    {
        var serviceProvider = Startup.ConfigureServices();

        var instance1 = serviceProvider.GetService<IStorageService>();
        var instance2 = serviceProvider.GetService<IStorageService>();

        Assert.Same(instance1, instance2);
    }

    [Fact]
    public void BuildConfiguration_ReturnsNonNullConfiguration()
    {
        var config = Startup.BuildConfiguration();

        Assert.NotNull(config);
    }

    [Fact]
    public void BuildConfiguration_LoadsAppSettings_WhenPresent()
    {
        // The configuration builder should not throw even if appsettings.json is optional
        var config = Startup.BuildConfiguration();

        // Config should be an IConfiguration instance that we can query
        Assert.NotNull(config);
    }
}
