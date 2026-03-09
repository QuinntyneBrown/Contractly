using Contractly.Commands.Search;
using Contractly.Models;
using Contractly.Services;
using Contractly.Tests.Profile;
using Xunit;

namespace Contractly.Tests.Search;

public class SearchCommandTests
{
    private readonly MockStorageService _storage = new();
    private readonly FakeConsole _console = new();

    [Fact]
    public async Task Search_NoResults_DisplaysNoResultsMessage()
    {
        var service = new EmptyJobSearchService();

        var result = await SearchCommand.ExecuteAsync(
            service, _storage, _console,
            keywords: new[] { "C#" },
            location: "Toronto",
            type: "both",
            remote: "any",
            minRate: null,
            sources: null);

        Assert.Equal(0, result);
        Assert.Contains("No job postings found", _console.GetOutput());
    }

    [Fact]
    public async Task Search_WithResults_DisplaysTable()
    {
        var service = new FakeJobSearchService(new List<JobPosting>
        {
            new()
            {
                Title = "C# Developer",
                Company = "Acme Corp",
                Location = "Toronto",
                JobType = "contract",
                RemoteType = "remote",
                Rate = 100m,
                Source = "Indeed",
                PostedDate = new DateTime(2026, 3, 1),
                Url = "https://example.com/1"
            }
        });

        var result = await SearchCommand.ExecuteAsync(
            service, _storage, _console,
            keywords: new[] { "C#" },
            location: "Toronto",
            type: "both",
            remote: "any",
            minRate: null,
            sources: null);

        var output = _console.GetOutput();

        Assert.Equal(0, result);
        Assert.Contains("C# Developer", output);
        Assert.Contains("Acme Corp", output);
        Assert.Contains("Toronto", output);
        Assert.Contains("contract", output);
        Assert.Contains("remote", output);
        Assert.Contains("$100/hr", output);
        Assert.Contains("Indeed", output);
        Assert.Contains("1 result(s) found", output);
    }

    [Fact]
    public async Task Search_ResultsSortedByDateDescending()
    {
        var service = new FakeJobSearchService(new List<JobPosting>
        {
            new()
            {
                Title = "Older Job",
                Company = "Old Co",
                PostedDate = new DateTime(2026, 1, 1),
                Location = "Toronto",
                JobType = "contract",
                RemoteType = "remote",
                Source = "Indeed"
            },
            new()
            {
                Title = "Newer Job",
                Company = "New Co",
                PostedDate = new DateTime(2026, 3, 1),
                Location = "Toronto",
                JobType = "permanent",
                RemoteType = "onsite",
                Source = "LinkedIn"
            }
        });

        var result = await SearchCommand.ExecuteAsync(
            service, _storage, _console,
            keywords: new[] { "Developer" },
            location: "Toronto",
            type: "both",
            remote: "any",
            minRate: null,
            sources: null);

        var output = _console.GetOutput();
        var newerIndex = output.IndexOf("Newer Job");
        var olderIndex = output.IndexOf("Older Job");

        Assert.Equal(0, result);
        Assert.True(newerIndex < olderIndex, "Newer job should appear before older job");
    }

    [Fact]
    public async Task Search_InvalidType_ReturnsError()
    {
        var service = new EmptyJobSearchService();

        var result = await SearchCommand.ExecuteAsync(
            service, _storage, _console,
            keywords: new[] { "C#" },
            location: "Toronto",
            type: "invalid",
            remote: "any",
            minRate: null,
            sources: null);

        Assert.Equal(1, result);
        Assert.Contains("Invalid --type value", _console.GetErrorOutput());
    }

    [Fact]
    public async Task Search_InvalidRemote_ReturnsError()
    {
        var service = new EmptyJobSearchService();

        var result = await SearchCommand.ExecuteAsync(
            service, _storage, _console,
            keywords: new[] { "C#" },
            location: "Toronto",
            type: "both",
            remote: "invalid",
            minRate: null,
            sources: null);

        Assert.Equal(1, result);
        Assert.Contains("Invalid --remote value", _console.GetErrorOutput());
    }

    [Fact]
    public async Task Search_NoKeywords_FallsBackToProfileSkills()
    {
        var profile = new Contractly.Models.Profile
        {
            Skills = new List<string> { "C#", "Azure" }
        };
        _storage.Seed("profile.json", profile);

        SearchCriteria? capturedCriteria = null;
        var service = new CapturingJobSearchService(criteria =>
        {
            capturedCriteria = criteria;
        });

        await SearchCommand.ExecuteAsync(
            service, _storage, _console,
            keywords: null,
            location: "Toronto",
            type: "both",
            remote: "any",
            minRate: null,
            sources: null);

        Assert.NotNull(capturedCriteria);
        Assert.Contains("C#", capturedCriteria!.Keywords);
        Assert.Contains("Azure", capturedCriteria.Keywords);
    }

    [Fact]
    public async Task Search_DefaultLocation_FallsBackToProfileLocation()
    {
        var profile = new Contractly.Models.Profile
        {
            Location = "Vancouver, BC"
        };
        _storage.Seed("profile.json", profile);

        SearchCriteria? capturedCriteria = null;
        var service = new CapturingJobSearchService(criteria =>
        {
            capturedCriteria = criteria;
        });

        await SearchCommand.ExecuteAsync(
            service, _storage, _console,
            keywords: new[] { "C#" },
            location: "Toronto",
            type: "both",
            remote: "any",
            minRate: null,
            sources: null);

        Assert.NotNull(capturedCriteria);
        Assert.Equal("Vancouver, BC", capturedCriteria!.Location);
    }

    [Fact]
    public async Task Search_ExplicitLocation_OverridesProfile()
    {
        var profile = new Contractly.Models.Profile
        {
            Location = "Vancouver, BC"
        };
        _storage.Seed("profile.json", profile);

        SearchCriteria? capturedCriteria = null;
        var service = new CapturingJobSearchService(criteria =>
        {
            capturedCriteria = criteria;
        });

        await SearchCommand.ExecuteAsync(
            service, _storage, _console,
            keywords: new[] { "C#" },
            location: "Montreal",
            type: "both",
            remote: "any",
            minRate: null,
            sources: null);

        Assert.NotNull(capturedCriteria);
        Assert.Equal("Montreal", capturedCriteria!.Location);
    }

    [Fact]
    public async Task Search_RateWithNoValue_DisplaysNA()
    {
        var service = new FakeJobSearchService(new List<JobPosting>
        {
            new()
            {
                Title = "Dev",
                Company = "Co",
                Location = "Toronto",
                JobType = "contract",
                RemoteType = "remote",
                Rate = null,
                Source = "Indeed",
                PostedDate = DateTime.Now
            }
        });

        var result = await SearchCommand.ExecuteAsync(
            service, _storage, _console,
            keywords: new[] { "Dev" },
            location: "Toronto",
            type: "both",
            remote: "any",
            minRate: null,
            sources: null);

        Assert.Equal(0, result);
        Assert.Contains("N/A", _console.GetOutput());
    }

    [Fact]
    public void SearchCommand_Create_HasAllOptions()
    {
        var command = SearchCommand.Create();

        Assert.Equal("search", command.Name);
        Assert.Contains(command.Options, o => o.Name == "keywords");
        Assert.Contains(command.Options, o => o.Name == "location");
        Assert.Contains(command.Options, o => o.Name == "type");
        Assert.Contains(command.Options, o => o.Name == "remote");
        Assert.Contains(command.Options, o => o.Name == "min-rate");
        Assert.Contains(command.Options, o => o.Name == "source");
    }

    // --- Test doubles ---

    private class EmptyJobSearchService : IJobSearchService
    {
        public Task<IReadOnlyList<JobPosting>> SearchAsync(SearchCriteria criteria)
        {
            IReadOnlyList<JobPosting> empty = Array.Empty<JobPosting>();
            return Task.FromResult(empty);
        }
    }

    private class FakeJobSearchService : IJobSearchService
    {
        private readonly IReadOnlyList<JobPosting> _results;

        public FakeJobSearchService(IReadOnlyList<JobPosting> results)
        {
            _results = results;
        }

        public Task<IReadOnlyList<JobPosting>> SearchAsync(SearchCriteria criteria)
        {
            return Task.FromResult(_results);
        }
    }

    private class CapturingJobSearchService : IJobSearchService
    {
        private readonly Action<SearchCriteria> _capture;

        public CapturingJobSearchService(Action<SearchCriteria> capture)
        {
            _capture = capture;
        }

        public Task<IReadOnlyList<JobPosting>> SearchAsync(SearchCriteria criteria)
        {
            _capture(criteria);
            IReadOnlyList<JobPosting> empty = Array.Empty<JobPosting>();
            return Task.FromResult(empty);
        }
    }
}
