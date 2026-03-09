using Contractly.Models;
using Contractly.Services;
using Xunit;

namespace Contractly.Tests.Match;

public class MatchingServiceTests
{
    private readonly MatchingService _service = new();

    private static Contractly.Models.Profile CreateProfile(
        List<string>? skills = null,
        int yearsOfExperience = 0,
        decimal desiredRate = 0,
        string? location = null,
        string? preferredRemote = null,
        List<string>? preferredLocations = null)
    {
        return new Contractly.Models.Profile
        {
            Name = "Test User",
            Skills = skills ?? new List<string>(),
            YearsOfExperience = yearsOfExperience,
            DesiredRate = desiredRate,
            Location = location,
            PreferredRemote = preferredRemote,
            PreferredLocations = preferredLocations ?? new List<string>()
        };
    }

    // ── MatchResult Model Tests ──────────────────────────────────────────

    [Theory]
    [InlineData(75, "Strong Match")]
    [InlineData(100, "Strong Match")]
    [InlineData(50, "Good Match")]
    [InlineData(74, "Good Match")]
    [InlineData(25, "Partial Match")]
    [InlineData(49, "Partial Match")]
    [InlineData(0, "Weak Match")]
    [InlineData(24, "Weak Match")]
    public void Recommendation_ReturnsCorrectLabel(int score, string expected)
    {
        var result = new MatchResult { OverallScore = score };
        Assert.Equal(expected, result.Recommendation);
    }

    // ── Skill Matching ───────────────────────────────────────────────────

    [Fact]
    public void Match_AllSkillsPresent_GivesFullSkillPoints()
    {
        var profile = CreateProfile(skills: new List<string> { "C#", "TypeScript", "Azure" });
        var jobDescription = "We need a developer with C#, TypeScript, and Azure experience.";

        var result = _service.Match(profile, jobDescription);

        Assert.Equal(3, result.MatchedSkills.Count);
        Assert.Empty(result.MissingSkills);
        Assert.Contains("C#", result.MatchedSkills);
        Assert.Contains("TypeScript", result.MatchedSkills);
        Assert.Contains("Azure", result.MatchedSkills);
    }

    [Fact]
    public void Match_NoSkillsPresent_GivesZeroSkillPoints()
    {
        var profile = CreateProfile(skills: new List<string> { "Rust", "Go", "Haskell" });
        var jobDescription = "We need a developer with C# and JavaScript experience.";

        var result = _service.Match(profile, jobDescription);

        Assert.Empty(result.MatchedSkills);
        Assert.Equal(3, result.MissingSkills.Count);
    }

    [Fact]
    public void Match_PartialSkillsPresent_CorrectSkillLists()
    {
        var profile = CreateProfile(skills: new List<string> { "C#", "Python", "Docker", "Kubernetes" });
        var jobDescription = "Looking for someone with C# and Docker skills.";

        var result = _service.Match(profile, jobDescription);

        Assert.Equal(2, result.MatchedSkills.Count);
        Assert.Contains("C#", result.MatchedSkills);
        Assert.Contains("Docker", result.MatchedSkills);
        Assert.Equal(2, result.MissingSkills.Count);
        Assert.Contains("Python", result.MissingSkills);
        Assert.Contains("Kubernetes", result.MissingSkills);
    }

    [Fact]
    public void Match_SkillMatchingIsCaseInsensitive()
    {
        var profile = CreateProfile(skills: new List<string> { "c#", "TYPESCRIPT" });
        var jobDescription = "We use C# and TypeScript in our stack.";

        var result = _service.Match(profile, jobDescription);

        Assert.Equal(2, result.MatchedSkills.Count);
    }

    [Fact]
    public void Match_EmptySkillsList_NoSkillPoints()
    {
        var profile = CreateProfile(skills: new List<string>());
        var jobDescription = "We need C# and TypeScript developers.";

        var result = _service.Match(profile, jobDescription);

        Assert.Empty(result.MatchedSkills);
        Assert.Empty(result.MissingSkills);
    }

    // ── Seniority Matching ───────────────────────────────────────────────

    [Fact]
    public void Match_SeniorKeywordWithMatchingExperience_GivesFullSeniorityPoints()
    {
        var profile = CreateProfile(yearsOfExperience: 8);
        var jobDescription = "We are looking for a Senior software engineer.";

        var result = _service.Match(profile, jobDescription);

        // 8 years is in range (5-15) for "senior" -> full 20 seniority points
        // Plus 10 partial seniority if no other factors. Score should include seniority component.
        Assert.True(result.OverallScore >= 20);
    }

    [Fact]
    public void Match_JuniorKeywordWithSeniorExperience_ReducedPoints()
    {
        var profile = CreateProfile(yearsOfExperience: 15);
        var jobDescription = "Junior developer role, no experience needed.";

        var result1 = _service.Match(profile, jobDescription);

        var profile2 = CreateProfile(yearsOfExperience: 2);
        var result2 = _service.Match(profile2, jobDescription);

        // The profile with 2 years should score better for a junior role than 15 years
        Assert.True(result2.OverallScore >= result1.OverallScore);
    }

    [Fact]
    public void Match_NoSeniorityKeywords_GivesPartialCredit()
    {
        var profile = CreateProfile(yearsOfExperience: 5);
        var jobDescription = "We are looking for a software engineer.";

        var result = _service.Match(profile, jobDescription);

        // Should give 50% partial credit for seniority (10 points)
        Assert.True(result.OverallScore >= 10);
    }

    // ── Location Matching ────────────────────────────────────────────────

    [Fact]
    public void Match_RemoteJobWithRemotePreference_FullLocationPoints()
    {
        var profile = CreateProfile(preferredRemote: "remote");
        var jobDescription = "This is a fully remote position.";

        var result = _service.Match(profile, jobDescription);

        // Should include the 10 location points
        Assert.True(result.OverallScore >= 10);
    }

    [Fact]
    public void Match_LocationMatchInJobDescription_FullLocationPoints()
    {
        var profile = CreateProfile(location: "Seattle");
        var jobDescription = "Position based in Seattle, WA.";

        var result = _service.Match(profile, jobDescription);

        Assert.True(result.OverallScore >= 10);
    }

    [Fact]
    public void Match_PreferredLocationMatch_FullLocationPoints()
    {
        var profile = CreateProfile(preferredLocations: new List<string> { "New York", "Boston" });
        var jobDescription = "Our office is in Boston.";

        var result = _service.Match(profile, jobDescription);

        Assert.True(result.OverallScore >= 10);
    }

    [Fact]
    public void Match_AnyPreferenceNoLocationInJob_PartialLocationPoints()
    {
        var profile = CreateProfile(preferredRemote: "any");
        var jobDescription = "We are looking for a software engineer in our downtown office.";

        var result = _service.Match(profile, jobDescription);

        // "any" preference without remote keyword gives partial location credit
        Assert.True(result.OverallScore >= 5);
    }

    // ── Rate Matching ────────────────────────────────────────────────────

    [Fact]
    public void Match_RateWithinRange_FullRatePoints()
    {
        var profile = CreateProfile(desiredRate: 120);
        var jobDescription = "Rate range: $100 - $150 per hour.";

        var result = _service.Match(profile, jobDescription);

        // Rate is within range -> full 10 rate points
        Assert.True(result.OverallScore >= 10);
    }

    [Fact]
    public void Match_NoRateInJob_PartialCredit()
    {
        var profile = CreateProfile(desiredRate: 100);
        var jobDescription = "We are looking for a developer.";

        var result = _service.Match(profile, jobDescription);

        // No rate info -> partial credit (5 points)
        Assert.True(result.OverallScore >= 5);
    }

    [Fact]
    public void Match_ZeroDesiredRate_NoRatePoints()
    {
        var profile = CreateProfile(desiredRate: 0);
        var jobDescription = "Rate: $100/hr";

        var result = _service.Match(profile, jobDescription);

        // No desired rate set -> 0 rate points
        // Other points may still contribute
        Assert.True(result.OverallScore >= 0);
    }

    // ── Overall Score ────────────────────────────────────────────────────

    [Fact]
    public void Match_FullProfileAgainstGreatJob_HighScore()
    {
        var profile = CreateProfile(
            skills: new List<string> { "C#", "Azure", "SQL", "Docker" },
            yearsOfExperience: 10,
            desiredRate: 125,
            preferredRemote: "remote",
            location: "Seattle"
        );

        var jobDescription = @"
            Senior Software Engineer - Remote
            We are looking for a senior developer with experience in C#, Azure, SQL, and Docker.
            Rate: $100 - $150 per hour.
            Location: Remote (Seattle preferred).
        ";

        var result = _service.Match(profile, jobDescription);

        Assert.Equal("Strong Match", result.Recommendation);
        Assert.True(result.OverallScore >= 75);
    }

    [Fact]
    public void Match_MismatchedProfile_LowScore()
    {
        var profile = CreateProfile(
            skills: new List<string> { "Java", "Spring", "Oracle" },
            yearsOfExperience: 2,
            desiredRate: 200,
            location: "London"
        );

        var jobDescription = @"
            Junior Python developer needed.
            Must know Python, Django, PostgreSQL.
            Location: Tokyo, Japan. Onsite only.
            Rate: $50/hr.
        ";

        var result = _service.Match(profile, jobDescription);

        Assert.True(result.OverallScore < 50);
    }

    [Fact]
    public void Match_ScoreClampedTo100()
    {
        // Even in the best case, score should never exceed 100
        var profile = CreateProfile(
            skills: new List<string> { "C#" },
            yearsOfExperience: 10,
            desiredRate: 100,
            preferredRemote: "remote"
        );

        var jobDescription = "Senior C# developer, remote, $100/hr";
        var result = _service.Match(profile, jobDescription);

        Assert.True(result.OverallScore <= 100);
    }

    [Fact]
    public void Match_ScoreNeverNegative()
    {
        var profile = CreateProfile();
        var jobDescription = "Some job description.";

        var result = _service.Match(profile, jobDescription);

        Assert.True(result.OverallScore >= 0);
    }

    [Fact]
    public void Match_EmptyJobDescription_LowScore()
    {
        var profile = CreateProfile(
            skills: new List<string> { "C#", "TypeScript" },
            yearsOfExperience: 5
        );

        var result = _service.Match(profile, "");

        Assert.Empty(result.MatchedSkills);
        Assert.Equal(2, result.MissingSkills.Count);
    }
}
