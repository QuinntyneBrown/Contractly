using Contractly.Models;

namespace Contractly.Services;

/// <summary>
/// Default implementation of IMatchingService.
/// Scores a job description against the user's profile using keyword matching.
/// </summary>
public class MatchingService : IMatchingService
{
    // Max points per category
    private const int MaxSkillPoints = 60;
    private const int MaxSeniorityPoints = 20;
    private const int MaxLocationPoints = 10;
    private const int MaxRatePoints = 10;

    // Seniority keyword groups mapped to approximate years-of-experience ranges
    private static readonly Dictionary<string, (int MinYears, int MaxYears)> SeniorityKeywords = new(StringComparer.OrdinalIgnoreCase)
    {
        { "junior",    (0, 3) },
        { "entry level", (0, 2) },
        { "mid-level", (3, 6) },
        { "mid level", (3, 6) },
        { "senior",    (5, 15) },
        { "lead",      (7, 20) },
        { "architect", (8, 25) },
        { "principal", (10, 30) },
        { "staff",     (8, 25) }
    };

    public MatchResult Match(Profile profile, string jobDescription)
    {
        var result = new MatchResult();
        var jobTextLower = jobDescription.ToLowerInvariant();

        double totalScore = 0;

        // ── Skills (up to 60 points) ──
        totalScore += ScoreSkills(profile, jobTextLower, result);

        // ── Seniority (up to 20 points) ──
        totalScore += ScoreSeniority(profile, jobTextLower);

        // ── Location (up to 10 points) ──
        totalScore += ScoreLocation(profile, jobTextLower);

        // ── Rate (up to 10 points) ──
        totalScore += ScoreRate(profile, jobTextLower);

        result.OverallScore = (int)Math.Round(Math.Clamp(totalScore, 0, 100));

        return result;
    }

    // ── Skills ────────────────────────────────────────────────────────────

    private static double ScoreSkills(Profile profile, string jobTextLower, MatchResult result)
    {
        if (profile.Skills.Count == 0)
            return 0;

        foreach (var skill in profile.Skills)
        {
            if (string.IsNullOrWhiteSpace(skill))
                continue;

            if (jobTextLower.Contains(skill.ToLowerInvariant()))
            {
                result.MatchedSkills.Add(skill);
            }
            else
            {
                result.MissingSkills.Add(skill);
            }
        }

        double ratio = (double)result.MatchedSkills.Count / profile.Skills.Count;
        return ratio * MaxSkillPoints;
    }

    // ── Seniority ─────────────────────────────────────────────────────────

    private static double ScoreSeniority(Profile profile, string jobTextLower)
    {
        if (profile.YearsOfExperience <= 0)
            return 0;

        // Find which seniority keywords appear in the job description
        var matchedRanges = new List<(int MinYears, int MaxYears)>();
        foreach (var kvp in SeniorityKeywords)
        {
            if (jobTextLower.Contains(kvp.Key.ToLowerInvariant()))
            {
                matchedRanges.Add(kvp.Value);
            }
        }

        if (matchedRanges.Count == 0)
        {
            // No seniority keywords found; give partial credit
            return MaxSeniorityPoints * 0.5;
        }

        // Check if the candidate's experience falls within any of the matched ranges
        foreach (var (minYears, maxYears) in matchedRanges)
        {
            if (profile.YearsOfExperience >= minYears && profile.YearsOfExperience <= maxYears)
            {
                return MaxSeniorityPoints; // Full points
            }
        }

        // Experience doesn't fall in any matched range; give partial credit based on proximity
        int closestDistance = matchedRanges
            .Select(r =>
            {
                if (profile.YearsOfExperience < r.MinYears)
                    return r.MinYears - profile.YearsOfExperience;
                if (profile.YearsOfExperience > r.MaxYears)
                    return profile.YearsOfExperience - r.MaxYears;
                return 0;
            })
            .Min();

        // Deduct 4 points per year of distance, minimum 0
        return Math.Max(0, MaxSeniorityPoints - closestDistance * 4);
    }

    // ── Location ──────────────────────────────────────────────────────────

    private static double ScoreLocation(Profile profile, string jobTextLower)
    {
        // If the job says "remote" and the user prefers remote, full match
        bool jobIsRemote = jobTextLower.Contains("remote");

        if (jobIsRemote &&
            !string.IsNullOrWhiteSpace(profile.PreferredRemote) &&
            (profile.PreferredRemote.Equals("remote", StringComparison.OrdinalIgnoreCase) ||
             profile.PreferredRemote.Equals("any", StringComparison.OrdinalIgnoreCase)))
        {
            return MaxLocationPoints;
        }

        // Check if the user's location or preferred locations appear in the job description
        if (!string.IsNullOrWhiteSpace(profile.Location) &&
            jobTextLower.Contains(profile.Location.ToLowerInvariant()))
        {
            return MaxLocationPoints;
        }

        foreach (var loc in profile.PreferredLocations)
        {
            if (!string.IsNullOrWhiteSpace(loc) &&
                jobTextLower.Contains(loc.ToLowerInvariant()))
            {
                return MaxLocationPoints;
            }
        }

        // If user preference is "any", give partial credit
        if (!string.IsNullOrWhiteSpace(profile.PreferredRemote) &&
            profile.PreferredRemote.Equals("any", StringComparison.OrdinalIgnoreCase))
        {
            return MaxLocationPoints * 0.5;
        }

        return 0;
    }

    // ── Rate ──────────────────────────────────────────────────────────────

    private static double ScoreRate(Profile profile, string jobTextLower)
    {
        if (profile.DesiredRate <= 0)
            return 0;

        // Try to find dollar amounts in the job description
        var rateMatches = System.Text.RegularExpressions.Regex.Matches(
            jobTextLower,
            @"\$\s*([\d,]+(?:\.\d{1,2})?)"
        );

        if (rateMatches.Count == 0)
        {
            // No rate info in job description; give partial credit
            return MaxRatePoints * 0.5;
        }

        var parsedRates = new List<decimal>();
        foreach (System.Text.RegularExpressions.Match m in rateMatches)
        {
            if (decimal.TryParse(m.Groups[1].Value.Replace(",", ""), out var parsed))
            {
                parsedRates.Add(parsed);
            }
        }

        if (parsedRates.Count == 0)
            return MaxRatePoints * 0.5;

        // Check if desired rate falls within or near the job's rate range
        var minRate = parsedRates.Min();
        var maxRate = parsedRates.Max();

        if (profile.DesiredRate >= minRate && profile.DesiredRate <= maxRate)
        {
            return MaxRatePoints; // Within range
        }

        // If only one rate value, treat it as the target
        if (parsedRates.Count == 1)
        {
            var ratio = profile.DesiredRate <= parsedRates[0]
                ? (double)(profile.DesiredRate / parsedRates[0])
                : (double)(parsedRates[0] / profile.DesiredRate);

            return ratio * MaxRatePoints;
        }

        // Outside range; check how far
        if (profile.DesiredRate < minRate)
        {
            var ratio = (double)(profile.DesiredRate / minRate);
            return ratio * MaxRatePoints;
        }
        else
        {
            var ratio = (double)(maxRate / profile.DesiredRate);
            return ratio * MaxRatePoints;
        }
    }
}
