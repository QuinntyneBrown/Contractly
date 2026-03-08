using Contractly.Commands.Profile;
using Xunit;

namespace Contractly.Tests.Profile;

public class ProfileShowCommandTests
{
    [Fact]
    public async Task ShowCommand_NoProfile_ShowsNotConfiguredMessage()
    {
        var storage = new MockStorageService();
        var console = new TestConsole();

        var result = await ProfileShowCommand.ExecuteAsync(storage, console);

        Assert.Equal(0, result);
        Assert.Contains("No profile configured", console.GetOutput());
    }

    [Fact]
    public async Task ShowCommand_WithProfile_DisplaysAllFields()
    {
        var storage = new MockStorageService();
        var console = new TestConsole();

        var profile = new Models.Profile
        {
            Name = "John Smith",
            Email = "john@example.com",
            Phone = "555-000-1234",
            Location = "Seattle, WA",
            Title = "Software Engineer",
            Summary = "Full-stack developer",
            Skills = new List<string> { "C#", "TypeScript" },
            YearsOfExperience = 8,
            DesiredRate = 125.50m,
            PreferredJobType = "contract",
            PreferredRemote = "remote",
            PreferredLocations = new List<string> { "Seattle", "Portland" }
        };
        storage.Seed("profile.json", profile);

        var result = await ProfileShowCommand.ExecuteAsync(storage, console);
        var output = console.GetOutput();

        Assert.Equal(0, result);
        Assert.Contains("John Smith", output);
        Assert.Contains("john@example.com", output);
        Assert.Contains("555-000-1234", output);
        Assert.Contains("Seattle, WA", output);
        Assert.Contains("Software Engineer", output);
        Assert.Contains("Full-stack developer", output);
        Assert.Contains("C#", output);
        Assert.Contains("TypeScript", output);
        Assert.Contains("8 years", output);
        Assert.Contains("contract", output);
        Assert.Contains("remote", output);
        Assert.Contains("Seattle", output);
        Assert.Contains("Portland", output);
    }

    [Fact]
    public async Task ShowCommand_PartialProfile_DisplaysOnlySetFields()
    {
        var storage = new MockStorageService();
        var console = new TestConsole();

        var profile = new Models.Profile
        {
            Name = "Jane Doe",
            Email = "jane@example.com"
        };
        storage.Seed("profile.json", profile);

        var result = await ProfileShowCommand.ExecuteAsync(storage, console);
        var output = console.GetOutput();

        Assert.Equal(0, result);
        Assert.Contains("Jane Doe", output);
        Assert.Contains("jane@example.com", output);
        Assert.DoesNotContain("Phone:", output);
        Assert.DoesNotContain("Location:", output);
    }
}
