using Contractly.Models;

namespace Contractly.Services;

/// <summary>
/// Scores a job description against the user's profile.
/// </summary>
public interface IMatchingService
{
    /// <summary>
    /// Analyzes a job description and returns a match result against the given profile.
    /// </summary>
    MatchResult Match(Profile profile, string jobDescription);
}
