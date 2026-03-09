namespace Contractly.Models;

/// <summary>
/// Represents a job posting returned from a search.
/// </summary>
public class JobPosting
{
    public string Title { get; set; } = string.Empty;
    public string Company { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public DateTime PostedDate { get; set; }
    public string Url { get; set; } = string.Empty;
    public string Source { get; set; } = string.Empty;
    public string JobType { get; set; } = string.Empty;
    public string RemoteType { get; set; } = string.Empty;
    public decimal? Rate { get; set; }
}
