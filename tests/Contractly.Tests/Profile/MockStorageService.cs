using Contractly.Services;

namespace Contractly.Tests.Profile;

/// <summary>
/// In-memory storage service for testing purposes.
/// </summary>
public class MockStorageService : IStorageService
{
    private readonly Dictionary<string, object> _store = new();

    public T? Load<T>(string name) where T : class
    {
        if (_store.TryGetValue(name, out var value))
        {
            return (T?)value;
        }
        return null;
    }

    public void Save<T>(string name, T data) where T : class
    {
        _store[name] = data;
    }

    /// <summary>
    /// Helper to pre-populate data for tests.
    /// </summary>
    public void Seed<T>(string name, T data) where T : class
    {
        _store[name] = data;
    }

    /// <summary>
    /// Helper to retrieve stored data for assertion.
    /// </summary>
    public T? Get<T>(string name) where T : class
    {
        return _store.TryGetValue(name, out var value) ? (T)value : null;
    }
}
