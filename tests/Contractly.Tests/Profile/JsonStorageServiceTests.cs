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
    public void LoadAsync_FileDoesNotExist_ReturnsNull()
    {
        var result = _service.Load<Contractly.Models.Profile>("nonexistent.json");
        Assert.Null(result);
    }

    [Fact]
    public void SaveAndLoad_RoundTrips_Correctly()
    {
        var profile = new Contractly.Models.Profile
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

        _service.Save("profile.json", profile);
        var loaded = _service.Load<Contractly.Models.Profile>("profile.json");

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
    public void SaveAsync_CreatesDirectory_IfNotExists()
    {
        Assert.False(Directory.Exists(_testDir));

        var profile = new Contractly.Models.Profile { Name = "Test" };
        _service.Save("profile.json", profile);

        Assert.True(Directory.Exists(_testDir));
        Assert.True(File.Exists(Path.Combine(_testDir, "profile.json")));
    }

    [Fact]
    public void SaveAsync_Overwrites_ExistingFile()
    {
        var profile1 = new Contractly.Models.Profile { Name = "First" };
        _service.Save("profile.json", profile1);

        var profile2 = new Contractly.Models.Profile { Name = "Second" };
        _service.Save("profile.json", profile2);

        var loaded = _service.Load<Contractly.Models.Profile>("profile.json");
        Assert.NotNull(loaded);
        Assert.Equal("Second", loaded.Name);
    }
}
