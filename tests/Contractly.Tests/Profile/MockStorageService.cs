using Contractly.Services;

namespace Contractly.Tests.Profile;

/// <summary>
/// In-memory storage service for testing purposes.
/// </summary>
public class MockStorageService : IStorageService
{
    private readonly Dictionary<string, object> _store = new();

    public Task<T?> LoadAsync<T>(string fileName) where T : class
    {
        if (_store.TryGetValue(fileName, out var value))
        {
            return Task.FromResult((T?)value);
        }
        return Task.FromResult<T?>(null);
    }

    public Task SaveAsync<T>(T data, string fileName) where T : class
    {
        _store[fileName] = data;
        return Task.CompletedTask;
    }

    /// <summary>
    /// Helper to pre-populate data for tests.
    /// </summary>
    public void Seed<T>(string fileName, T data) where T : class
    {
        _store[fileName] = data;
    }

    /// <summary>
    /// Helper to retrieve stored data for assertion.
    /// </summary>
    public T? Get<T>(string fileName) where T : class
    {
        return _store.TryGetValue(fileName, out var value) ? (T)value : null;
    }
}
