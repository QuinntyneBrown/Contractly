using Contractly.Commands.Match;
using Contractly.Models;
using Contractly.Services;
using Contractly.Tests.Profile;
using Xunit;

namespace Contractly.Tests.Match;

public class MatchCommandTests
{
    private static Models.Profile CreateTestProfile()
    {
        return new Models.Profile
        {
            Name = "Jane Developer",
            Skills = new List<string> { "C#", "Azure", "SQL" },
            YearsOfExperience = 8,
            DesiredRate = 120m,
            Location = "Seattle",
            PreferredRemote = "remote"
        };
    }

    // ── No Profile ───────────────────────────────────────────────────────

    [Fact]
    public async Task Execute_NoProfile_ReturnsErrorAndMessage()
    {
        var storage = new MockStorageService();
        var matchingService = new MatchingService();
        var httpClient = new HttpClient();
        var console = new FakeConsole();

        var result = await MatchCommand.ExecuteAsync(
            storage, matchingService, httpClient, console,
            filePath: null, url: null, stdinReader: new StringReader("some job"));

        Assert.Equal(1, result);
        Assert.Contains("No profile configured", console.GetOutput());
    }

    // ── No Input Source ──────────────────────────────────────────────────

    [Fact]
    public async Task Execute_NoInput_ReturnsErrorAndMessage()
    {
        var storage = new MockStorageService();
        storage.Seed("profile.json", CreateTestProfile());
        var matchingService = new MatchingService();
        var httpClient = new HttpClient();
        var console = new FakeConsole();

        // Empty stdin
        var result = await MatchCommand.ExecuteAsync(
            storage, matchingService, httpClient, console,
            filePath: null, url: null, stdinReader: new StringReader(""));

        Assert.Equal(1, result);
        Assert.Contains("No job description provided", console.GetOutput());
    }

    // ── File Input ───────────────────────────────────────────────────────

    [Fact]
    public async Task Execute_WithFile_MatchesAndDisplaysResults()
    {
        var storage = new MockStorageService();
        storage.Seed("profile.json", CreateTestProfile());
        var matchingService = new MatchingService();
        var httpClient = new HttpClient();
        var console = new FakeConsole();

        // Create a temp file with job description
        var tempFile = Path.GetTempFileName();
        try
        {
            await File.WriteAllTextAsync(tempFile,
                "Senior C# developer needed with Azure and SQL experience. Remote position. Rate: $100-$150/hr.");

            var result = await MatchCommand.ExecuteAsync(
                storage, matchingService, httpClient, console,
                filePath: tempFile, url: null);

            Assert.Equal(0, result);
            var output = console.GetOutput();
            Assert.Contains("Overall Match:", output);
            Assert.Contains("Matched Skills:", output);
            Assert.Contains("Recommendation:", output);
            Assert.Contains("C#", output);
            Assert.Contains("Azure", output);
            Assert.Contains("SQL", output);
        }
        finally
        {
            File.Delete(tempFile);
        }
    }

    [Fact]
    public async Task Execute_WithNonexistentFile_ReturnsError()
    {
        var storage = new MockStorageService();
        storage.Seed("profile.json", CreateTestProfile());
        var matchingService = new MatchingService();
        var httpClient = new HttpClient();
        var console = new FakeConsole();

        var result = await MatchCommand.ExecuteAsync(
            storage, matchingService, httpClient, console,
            filePath: "/nonexistent/path/file.txt", url: null);

        Assert.Equal(1, result);
        Assert.Contains("File not found", console.GetOutput());
    }

    // ── Stdin Input ──────────────────────────────────────────────────────

    [Fact]
    public async Task Execute_WithStdin_MatchesAndDisplaysResults()
    {
        var storage = new MockStorageService();
        storage.Seed("profile.json", CreateTestProfile());
        var matchingService = new MatchingService();
        var httpClient = new HttpClient();
        var console = new FakeConsole();

        var stdinReader = new StringReader(
            "We need a senior developer with C# and SQL skills. Remote OK.");

        var result = await MatchCommand.ExecuteAsync(
            storage, matchingService, httpClient, console,
            filePath: null, url: null, stdinReader: stdinReader);

        Assert.Equal(0, result);
        var output = console.GetOutput();
        Assert.Contains("Overall Match:", output);
        Assert.Contains("C#", output);
        Assert.Contains("SQL", output);
    }

    // ── Display Format ───────────────────────────────────────────────────

    [Fact]
    public void DisplayResult_ShowsAllSections()
    {
        var console = new FakeConsole();
        var matchResult = new MatchResult
        {
            OverallScore = 80,
            MatchedSkills = new List<string> { "C#", "Azure" },
            MissingSkills = new List<string> { "Python" }
        };

        MatchCommand.DisplayResult(matchResult, console);
        var output = console.GetOutput();

        Assert.Contains("Overall Match: 80% - Strong Match", output);
        Assert.Contains("Matched Skills:", output);
        Assert.Contains("+ C#", output);
        Assert.Contains("+ Azure", output);
        Assert.Contains("Missing Skills:", output);
        Assert.Contains("- Python", output);
        Assert.Contains("Recommendation: Strong Match", output);
    }

    [Fact]
    public void DisplayResult_NoMatchedSkills_ShowsNone()
    {
        var console = new FakeConsole();
        var matchResult = new MatchResult
        {
            OverallScore = 10,
            MatchedSkills = new List<string>(),
            MissingSkills = new List<string> { "C#", "Azure" }
        };

        MatchCommand.DisplayResult(matchResult, console);
        var output = console.GetOutput();

        Assert.Contains("Matched Skills: (none)", output);
    }

    [Fact]
    public void DisplayResult_NoMissingSkills_ShowsNone()
    {
        var console = new FakeConsole();
        var matchResult = new MatchResult
        {
            OverallScore = 90,
            MatchedSkills = new List<string> { "C#" },
            MissingSkills = new List<string>()
        };

        MatchCommand.DisplayResult(matchResult, console);
        var output = console.GetOutput();

        Assert.Contains("Missing Skills: (none)", output);
    }

    // ── URL Error Handling ───────────────────────────────────────────────

    [Fact]
    public async Task Execute_WithInvalidUrl_ReturnsError()
    {
        var storage = new MockStorageService();
        storage.Seed("profile.json", CreateTestProfile());
        var matchingService = new MatchingService();
        var httpClient = new HttpClient();
        var console = new FakeConsole();

        var result = await MatchCommand.ExecuteAsync(
            storage, matchingService, httpClient, console,
            filePath: null, url: "http://invalid.localhost.test:99999/nonexistent");

        Assert.Equal(1, result);
        Assert.Contains("Error fetching URL", console.GetOutput());
    }
}
