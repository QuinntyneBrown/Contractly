namespace Contractly.Models;

/// <summary>
/// Represents a user's professional profile used for contract matching and resume generation.
/// </summary>
public class Profile
{
    public string? Name { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Location { get; set; }
    public string? Title { get; set; }
    public string? Summary { get; set; }
    public List<string> Skills { get; set; } = new();
    public int YearsOfExperience { get; set; }
    public decimal DesiredRate { get; set; }

    /// <summary>
    /// Preferred job type: "contract", "permanent", or "both".
    /// </summary>
    public string? PreferredJobType { get; set; }

    /// <summary>
    /// Remote work preference: "remote", "hybrid", "onsite", or "any".
    /// </summary>
    public string? PreferredRemote { get; set; }

    public List<string> PreferredLocations { get; set; } = new();
}
