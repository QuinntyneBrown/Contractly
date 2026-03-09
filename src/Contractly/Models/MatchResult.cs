namespace Contractly.Models;

/// <summary>
/// Represents the result of matching a job description against a user's profile.
/// </summary>
public class MatchResult
{
    /// <summary>
    /// Overall match score from 0 to 100.
    /// </summary>
    public int OverallScore { get; set; }

    /// <summary>
    /// Skills from the profile that were found in the job description.
    /// </summary>
    public List<string> MatchedSkills { get; set; } = new();

    /// <summary>
    /// Skills from the profile that were not found in the job description.
    /// </summary>
    public List<string> MissingSkills { get; set; } = new();

    /// <summary>
    /// Human-readable recommendation based on the overall score.
    /// "Strong Match" (>=75), "Good Match" (>=50), "Partial Match" (>=25), "Weak Match" (&lt;25).
    /// </summary>
    public string Recommendation => OverallScore switch
    {
        >= 75 => "Strong Match",
        >= 50 => "Good Match",
        >= 25 => "Partial Match",
        _ => "Weak Match"
    };
}
