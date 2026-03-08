namespace Contractly.Models;

/// <summary>
/// Represents a single job or contract application.
/// </summary>
public class Application
{
    public Guid Id { get; set; }
    public string Company { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public DateTime DateApplied { get; set; }
    public ApplicationStatus Status { get; set; }
    public string? Notes { get; set; }
    public string? Url { get; set; }
    public decimal? Rate { get; set; }
    public string? ContactName { get; set; }
    public string? ContactEmail { get; set; }
}
