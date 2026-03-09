namespace Contractly.Models;

/// <summary>
/// Represents the criteria used to search for job postings.
/// </summary>
public class SearchCriteria
{
    public string[] Keywords { get; set; } = Array.Empty<string>();
    public string Location { get; set; } = "Toronto";
    public string Type { get; set; } = "both";
    public string Remote { get; set; } = "any";
    public decimal? MinRate { get; set; }
    public string[] Sources { get; set; } = Array.Empty<string>();
}
