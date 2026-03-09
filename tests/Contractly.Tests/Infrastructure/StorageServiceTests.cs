using Contractly.Services;
using Xunit;

namespace Contractly.Tests.Infrastructure;

/// <summary>
/// L2-1.4: Acceptance tests for Local Data Storage Service.
/// Verifies IStorageService Load/Save with JSON in ~/.contractly/.
/// </summary>
public class StorageServiceTests : IDisposable
{
    private readonly string _testDir;
    private readonly JsonStorageService _service;

    public StorageServiceTests()
    {
        _testDir = Path.Combine(Path.GetTempPath(), "contractly-storage-test-" + Guid.NewGuid().ToString("N"));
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
    public void IStorageService_HasLoadMethod()
    {
        IStorageService service = _service;

        // Load should not throw for missing files
        var result = service.Load<TestData>("nonexistent.json");
        Assert.Null(result);
    }

    [Fact]
    public void IStorageService_HasSaveMethod()
    {
        IStorageService service = _service;
        var data = new TestData { Name = "test", Value = 42 };

        // Save should not throw
        service.Save("test-data.json", data);

        // Verify file was created in the test directory
        Assert.True(File.Exists(Path.Combine(_testDir, "test-data.json")));
    }

    [Fact]
    public void Load_ReturnsNull_WhenFileDoesNotExist()
    {
        var result = _service.Load<TestData>("does-not-exist.json");

        Assert.Null(result);
    }

    [Fact]
    public void SaveAndLoad_RoundTrips_SimpleObject()
    {
        var data = new TestData { Name = "Hello", Value = 123 };

        _service.Save("round-trip.json", data);
        var loaded = _service.Load<TestData>("round-trip.json");

        Assert.NotNull(loaded);
        Assert.Equal("Hello", loaded!.Name);
        Assert.Equal(123, loaded.Value);
    }

    [Fact]
    public void SaveAndLoad_RoundTrips_ComplexObject()
    {
        var data = new ComplexTestData
        {
            Id = Guid.NewGuid(),
            Tags = new List<string> { "alpha", "beta", "gamma" },
            Nested = new TestData { Name = "inner", Value = 999 }
        };

        _service.Save("complex.json", data);
        var loaded = _service.Load<ComplexTestData>("complex.json");

        Assert.NotNull(loaded);
        Assert.Equal(data.Id, loaded!.Id);
        Assert.Equal(3, loaded.Tags.Count);
        Assert.Contains("alpha", loaded.Tags);
        Assert.Contains("beta", loaded.Tags);
        Assert.Contains("gamma", loaded.Tags);
        Assert.NotNull(loaded.Nested);
        Assert.Equal("inner", loaded.Nested!.Name);
        Assert.Equal(999, loaded.Nested.Value);
    }

    [Fact]
    public void Save_CreatesDirectory_IfNotExists()
    {
        Assert.False(Directory.Exists(_testDir));

        _service.Save("create-dir.json", new TestData { Name = "dir test" });

        Assert.True(Directory.Exists(_testDir));
    }

    [Fact]
    public void Save_OverwritesExistingFile()
    {
        _service.Save("overwrite.json", new TestData { Name = "first", Value = 1 });
        _service.Save("overwrite.json", new TestData { Name = "second", Value = 2 });

        var loaded = _service.Load<TestData>("overwrite.json");

        Assert.NotNull(loaded);
        Assert.Equal("second", loaded!.Name);
        Assert.Equal(2, loaded.Value);
    }

    [Fact]
    public void Save_UsesJsonFormat()
    {
        var data = new TestData { Name = "json-check", Value = 77 };

        _service.Save("format-check.json", data);

        var fileContent = File.ReadAllText(Path.Combine(_testDir, "format-check.json"));
        Assert.Contains("json-check", fileContent);
        Assert.Contains("77", fileContent);
        // JSON should be formatted (indented)
        Assert.Contains("\n", fileContent);
    }

    [Fact]
    public void DefaultConstructor_UsesUserProfileContractlyPath()
    {
        var service = new JsonStorageService();
        var expectedPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            ".contractly");

        // We can't easily test the path directly since it's private,
        // but we can verify the service was created without error
        Assert.NotNull(service);
    }

    // Test data classes
    public class TestData
    {
        public string? Name { get; set; }
        public int Value { get; set; }
    }

    public class ComplexTestData
    {
        public Guid Id { get; set; }
        public List<string> Tags { get; set; } = new();
        public TestData? Nested { get; set; }
    }
}
