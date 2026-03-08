namespace Contractly.Services;

/// <summary>
/// Provides local data storage for JSON-serialized objects.
/// Files are stored in ~/.contractly/.
/// </summary>
public interface IStorageService
{
    /// <summary>
    /// Loads an object of type T from the named JSON file.
    /// Returns default(T) if the file does not exist.
    /// </summary>
    T? Load<T>(string name) where T : class;

    /// <summary>
    /// Saves an object of type T to the named JSON file.
    /// </summary>
    void Save<T>(string name, T data) where T : class;
}
