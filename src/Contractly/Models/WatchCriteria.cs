namespace Contractly.Models;

/// <summary>
/// Represents a saved watch with search criteria for monitoring new job postings.
/// </summary>
public class WatchCriteria
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public List<string> Keywords { get; set; } = new();
    public string Location { get; set; } = string.Empty;
    public string JobType { get; set; } = string.Empty;
    public string RemoteType { get; set; } = string.Empty;
    public decimal? MinRate { get; set; }
    public List<string> Sources { get; set; } = new();
    public DateTime CreatedDate { get; set; }
    public DateTime? LastCheckedDate { get; set; }
}
