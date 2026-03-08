using Contractly.Services;
using Xunit;

namespace Contractly.Tests.Profile;

public class JsonStorageServiceTests : IDisposable
{
    private readonly string _testDir;
    private readonly JsonStorageService _service;

    public JsonStorageServiceTests()
    {
        _testDir = Path.Combine(Path.GetTempPath(), "contractly-test-" + Guid.NewGuid().ToString("N"));
        _service = new JsonStorageService(_testDir);
    }

    public void Dispose()
    {
        if (Directory.Exists(_testDir))
        {
            Directory.Delete(_testDir, recursive: true);
        }
    }

    [Fact]
    public async Task LoadAsync_FileDoesNotExist_ReturnsNull()
    {
        var result = await _service.LoadAsync<Models.Profile>("nonexistent.json");
        Assert.Null(result);
    }

    [Fact]
    public async Task SaveAndLoad_RoundTrips_Correctly()
    {
        var profile = new Models.Profile
        {
            Name = "Test User",
            Email = "test@example.com",
            Skills = new List<string> { "C#", "Python" },
            YearsOfExperience = 5,
            DesiredRate = 100.50m,
            PreferredJobType = "contract",
            PreferredRemote = "remote",
            PreferredLocations = new List<string> { "NYC", "SF" }
        };

        await _service.SaveAsync(profile, "profile.json");
        var loaded = await _service.LoadAsync<Models.Profile>("profile.json");

        Assert.NotNull(loaded);
        Assert.Equal("Test User", loaded.Name);
        Assert.Equal("test@example.com", loaded.Email);
        Assert.Equal(2, loaded.Skills.Count);
        Assert.Contains("C#", loaded.Skills);
        Assert.Contains("Python", loaded.Skills);
        Assert.Equal(5, loaded.YearsOfExperience);
        Assert.Equal(100.50m, loaded.DesiredRate);
        Assert.Equal("contract", loaded.PreferredJobType);
        Assert.Equal("remote", loaded.PreferredRemote);
        Assert.Equal(2, loaded.PreferredLocations.Count);
    }

    [Fact]
    public async Task SaveAsync_CreatesDirectory_IfNotExists()
    {
        Assert.False(Directory.Exists(_testDir));

        var profile = new Models.Profile { Name = "Test" };
        await _service.SaveAsync(profile, "profile.json");

        Assert.True(Directory.Exists(_testDir));
        Assert.True(File.Exists(Path.Combine(_testDir, "profile.json")));
    }

    [Fact]
    public async Task SaveAsync_Overwrites_ExistingFile()
    {
        var profile1 = new Models.Profile { Name = "First" };
        await _service.SaveAsync(profile1, "profile.json");

        var profile2 = new Models.Profile { Name = "Second" };
        await _service.SaveAsync(profile2, "profile.json");

        var loaded = await _service.LoadAsync<Models.Profile>("profile.json");
        Assert.NotNull(loaded);
        Assert.Equal("Second", loaded.Name);
    }
}
