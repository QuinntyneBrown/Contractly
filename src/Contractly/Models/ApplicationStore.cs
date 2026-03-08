namespace Contractly.Models;

/// <summary>
/// Container for persisting a list of applications to storage.
/// </summary>
public class ApplicationStore
{
    public List<Application> Applications { get; set; } = new();
}
