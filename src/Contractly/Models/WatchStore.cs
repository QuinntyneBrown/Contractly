namespace Contractly.Models;

/// <summary>
/// Container for persisting a list of watch criteria to storage.
/// </summary>
public class WatchStore
{
    public List<WatchCriteria> Watches { get; set; } = new();
}
