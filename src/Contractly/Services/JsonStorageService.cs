using System.Text.Json;

namespace Contractly.Services;

/// <summary>
/// Stores and loads data as JSON files in the ~/.contractly/ directory.
/// </summary>
public class JsonStorageService : IStorageService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    private readonly string _baseDirectory;

    public JsonStorageService()
        : this(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            ".contractly"))
    {
    }

    /// <summary>
    /// Constructor that accepts a custom base directory, primarily for testing.
    /// </summary>
    public JsonStorageService(string baseDirectory)
    {
        _baseDirectory = baseDirectory;
    }

    public T? Load<T>(string name) where T : class
    {
        var filePath = GetFilePath(name);

        if (!File.Exists(filePath))
        {
            return null;
        }

        var json = File.ReadAllText(filePath);
        return JsonSerializer.Deserialize<T>(json, JsonOptions);
    }

    public void Save<T>(string name, T data) where T : class
    {
        Directory.CreateDirectory(_baseDirectory);

        var filePath = GetFilePath(name);
        var json = JsonSerializer.Serialize(data, JsonOptions);
        File.WriteAllText(filePath, json);
    }

    private string GetFilePath(string name)
    {
        return Path.Combine(_baseDirectory, name);
    }
}
