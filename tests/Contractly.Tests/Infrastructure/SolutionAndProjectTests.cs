using Xunit;

namespace Contractly.Tests.Infrastructure;

/// <summary>
/// L2-1.1: Acceptance tests for Solution and Project Setup.
/// Verifies the project targets net8.0 and has required NuGet packages.
/// </summary>
public class SolutionAndProjectTests
{
    [Fact]
    public void ConsoleApp_Targets_Net8()
    {
        // The Contractly project targets net8.0.
        // If this test compiles and runs, we know it targets the correct framework.
        // Additionally, verify assembly metadata.
        var assembly = typeof(Contractly.Startup).Assembly;
        var targetFramework = assembly
            .GetCustomAttributes(typeof(System.Runtime.Versioning.TargetFrameworkAttribute), false)
            .Cast<System.Runtime.Versioning.TargetFrameworkAttribute>()
            .FirstOrDefault();

        Assert.NotNull(targetFramework);
        // FrameworkName is in the format ".NETCoreApp,Version=v8.0"
        Assert.Contains("v8.0", targetFramework!.FrameworkName, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void SystemCommandLine_IsAvailable()
    {
        // Verify System.CommandLine is loaded
        var commandType = typeof(System.CommandLine.Command);
        Assert.NotNull(commandType);
    }

    [Fact]
    public void DependencyInjection_IsAvailable()
    {
        // Verify Microsoft.Extensions.DependencyInjection is loaded
        var serviceCollectionType = typeof(Microsoft.Extensions.DependencyInjection.ServiceCollection);
        Assert.NotNull(serviceCollectionType);
    }

    [Fact]
    public void Configuration_IsAvailable()
    {
        // Verify Microsoft.Extensions.Configuration is loaded
        var configType = typeof(Microsoft.Extensions.Configuration.IConfiguration);
        Assert.NotNull(configType);
    }

    [Fact]
    public void ConfigurationJson_IsAvailable()
    {
        // Verify Microsoft.Extensions.Configuration.Json is loaded
        var jsonConfigType = typeof(Microsoft.Extensions.Configuration.JsonConfigurationExtensions);
        Assert.NotNull(jsonConfigType);
    }
}
