using Contractly.Commands.Profile;
using Xunit;

namespace Contractly.Tests.Profile;

public class ProfileUpdateCommandTests
{
    [Fact]
    public async Task UpdateCommand_NewProfile_CreatesProfile()
    {
        var storage = new MockStorageService();
        var console = new TestConsole();

        var result = await ProfileUpdateCommand.ExecuteAsync(
            storage, console, name: "Alice Johnson", email: "alice@example.com");

        Assert.Equal(0, result);
        Assert.Contains("Profile updated successfully", console.GetOutput());

        var saved = storage.Get<Models.Profile>("profile.json");
        Assert.NotNull(saved);
        Assert.Equal("Alice Johnson", saved.Name);
        Assert.Equal("alice@example.com", saved.Email);
    }

    [Fact]
    public async Task UpdateCommand_ExistingProfile_UpdatesFields()
    {
        var storage = new MockStorageService();
        var console = new TestConsole();

        var existing = new Models.Profile { Name = "Old Name", Email = "old@example.com" };
        storage.Seed("profile.json", existing);

        var result = await ProfileUpdateCommand.ExecuteAsync(
            storage, console, name: "New Name");

        Assert.Equal(0, result);
        var saved = storage.Get<Models.Profile>("profile.json");
        Assert.NotNull(saved);
        Assert.Equal("New Name", saved.Name);
        Assert.Equal("old@example.com", saved.Email); // unchanged
    }

    [Fact]
    public async Task UpdateCommand_AddSkill_AddsToList()
    {
        var storage = new MockStorageService();
        var console = new TestConsole();

        var result = await ProfileUpdateCommand.ExecuteAsync(
            storage, console, addSkill: "C#");

        Assert.Equal(0, result);
        var saved = storage.Get<Models.Profile>("profile.json");
        Assert.NotNull(saved);
        Assert.Contains("C#", saved.Skills);
    }

    [Fact]
    public async Task UpdateCommand_AddDuplicateSkill_DoesNotAdd()
    {
        var storage = new MockStorageService();
        var console = new TestConsole();

        var existing = new Models.Profile { Skills = new List<string> { "C#" } };
        storage.Seed("profile.json", existing);

        var result = await ProfileUpdateCommand.ExecuteAsync(
            storage, console, addSkill: "c#"); // case-insensitive match

        Assert.Equal(0, result);
        Assert.Contains("already exists", console.GetOutput());
        var saved = storage.Get<Models.Profile>("profile.json");
        Assert.NotNull(saved);
        Assert.Single(saved.Skills);
    }

    [Fact]
    public async Task UpdateCommand_RemoveSkill_RemovesFromList()
    {
        var storage = new MockStorageService();
        var console = new TestConsole();

        var existing = new Models.Profile { Skills = new List<string> { "C#", "Python" } };
        storage.Seed("profile.json", existing);

        var result = await ProfileUpdateCommand.ExecuteAsync(
            storage, console, removeSkill: "C#");

        Assert.Equal(0, result);
        var saved = storage.Get<Models.Profile>("profile.json");
        Assert.NotNull(saved);
        Assert.DoesNotContain("C#", saved.Skills);
        Assert.Contains("Python", saved.Skills);
    }

    [Fact]
    public async Task UpdateCommand_RemoveNonexistentSkill_ShowsMessage()
    {
        var storage = new MockStorageService();
        var console = new TestConsole();

        var existing = new Models.Profile { Skills = new List<string> { "C#" } };
        storage.Seed("profile.json", existing);

        var result = await ProfileUpdateCommand.ExecuteAsync(
            storage, console, removeSkill: "Java");

        Assert.Equal(0, result);
        Assert.Contains("not found", console.GetOutput());
    }

    [Fact]
    public async Task UpdateCommand_InvalidJobType_ReturnsError()
    {
        var storage = new MockStorageService();
        var console = new TestConsole();

        var result = await ProfileUpdateCommand.ExecuteAsync(
            storage, console, jobType: "invalid");

        Assert.Equal(1, result);
        Assert.Contains("Invalid job type", console.GetOutput());
    }

    [Fact]
    public async Task UpdateCommand_ValidJobType_UpdatesProfile()
    {
        var storage = new MockStorageService();
        var console = new TestConsole();

        var result = await ProfileUpdateCommand.ExecuteAsync(
            storage, console, jobType: "Contract"); // should normalize to lowercase

        Assert.Equal(0, result);
        var saved = storage.Get<Models.Profile>("profile.json");
        Assert.NotNull(saved);
        Assert.Equal("contract", saved.PreferredJobType);
    }

    [Fact]
    public async Task UpdateCommand_InvalidRemote_ReturnsError()
    {
        var storage = new MockStorageService();
        var console = new TestConsole();

        var result = await ProfileUpdateCommand.ExecuteAsync(
            storage, console, remote: "invalid");

        Assert.Equal(1, result);
        Assert.Contains("Invalid remote preference", console.GetOutput());
    }

    [Fact]
    public async Task UpdateCommand_ValidRemote_UpdatesProfile()
    {
        var storage = new MockStorageService();
        var console = new TestConsole();

        var result = await ProfileUpdateCommand.ExecuteAsync(
            storage, console, remote: "Hybrid");

        Assert.Equal(0, result);
        var saved = storage.Get<Models.Profile>("profile.json");
        Assert.NotNull(saved);
        Assert.Equal("hybrid", saved.PreferredRemote);
    }

    [Fact]
    public async Task UpdateCommand_SetRate_UpdatesProfile()
    {
        var storage = new MockStorageService();
        var console = new TestConsole();

        var result = await ProfileUpdateCommand.ExecuteAsync(
            storage, console, rate: 150.00m);

        Assert.Equal(0, result);
        var saved = storage.Get<Models.Profile>("profile.json");
        Assert.NotNull(saved);
        Assert.Equal(150.00m, saved.DesiredRate);
    }

    [Fact]
    public async Task UpdateCommand_AddLocation_AddsToList()
    {
        var storage = new MockStorageService();
        var console = new TestConsole();

        var result = await ProfileUpdateCommand.ExecuteAsync(
            storage, console, addLocation: "New York");

        Assert.Equal(0, result);
        var saved = storage.Get<Models.Profile>("profile.json");
        Assert.NotNull(saved);
        Assert.Contains("New York", saved.PreferredLocations);
    }

    [Fact]
    public async Task UpdateCommand_RemoveLocation_RemovesFromList()
    {
        var storage = new MockStorageService();
        var console = new TestConsole();

        var existing = new Models.Profile
        {
            PreferredLocations = new List<string> { "New York", "Seattle" }
        };
        storage.Seed("profile.json", existing);

        var result = await ProfileUpdateCommand.ExecuteAsync(
            storage, console, removeLocation: "New York");

        Assert.Equal(0, result);
        var saved = storage.Get<Models.Profile>("profile.json");
        Assert.NotNull(saved);
        Assert.DoesNotContain("New York", saved.PreferredLocations);
        Assert.Contains("Seattle", saved.PreferredLocations);
    }

    [Fact]
    public async Task UpdateCommand_NoOptions_ShowsNoChangesMessage()
    {
        var storage = new MockStorageService();
        var console = new TestConsole();

        var result = await ProfileUpdateCommand.ExecuteAsync(storage, console);

        Assert.Equal(0, result);
        Assert.Contains("No changes specified", console.GetOutput());
    }
}
