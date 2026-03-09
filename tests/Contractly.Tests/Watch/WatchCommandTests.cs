using Contractly.Commands.Watch;
using Contractly.Models;
using Contractly.Services;
using Contractly.Tests.Profile;

namespace Contractly.Tests.Watch;

public class WatchCommandTests
{
    private readonly MockStorageService _storage = new();
    private readonly FakeConsole _console = new();
    private readonly MockJobSearchService _searchService = new();

    // ── Add Command Tests ────────────────────────────────────────────────

    [Fact]
    public void Add_CreatesWatchWithName()
    {
        var result = WatchCommandGroup.ExecuteAdd(
            _storage, _console,
            name: "My Watch",
            keywords: null, location: null, type: null,
            remote: null, minRate: null, sources: null);

        Assert.Equal(0, result);

        var store = _storage.Load<WatchStore>("watches.json");
        Assert.NotNull(store);
        Assert.Single(store!.Watches);

        var watch = store.Watches[0];
        Assert.Equal("My Watch", watch.Name);
        Assert.NotEqual(Guid.Empty, watch.Id);
    }

    [Fact]
    public void Add_CreatesWatchWithAllOptions()
    {
        var result = WatchCommandGroup.ExecuteAdd(
            _storage, _console,
            name: "Full Watch",
            keywords: new[] { "C#", ".NET" },
            location: "Toronto",
            type: "contract",
            remote: "remote",
            minRate: 150.00m,
            sources: new[] { "LinkedIn" });

        Assert.Equal(0, result);

        var store = _storage.Load<WatchStore>("watches.json");
        var watch = store!.Watches[0];

        Assert.Equal("Full Watch", watch.Name);
        Assert.Equal(new List<string> { "C#", ".NET" }, watch.Keywords);
        Assert.Equal("Toronto", watch.Location);
        Assert.Equal("contract", watch.JobType);
        Assert.Equal("remote", watch.RemoteType);
        Assert.Equal(150.00m, watch.MinRate);
        Assert.Equal(new List<string> { "LinkedIn" }, watch.Sources);
    }

    [Fact]
    public void Add_MultipleWatches_AllPersisted()
    {
        WatchCommandGroup.ExecuteAdd(
            _storage, _console,
            "Watch A", null, null, null, null, null, null);

        WatchCommandGroup.ExecuteAdd(
            _storage, _console,
            "Watch B", null, null, null, null, null, null);

        var store = _storage.Load<WatchStore>("watches.json");
        Assert.Equal(2, store!.Watches.Count);
    }

    [Fact]
    public void Add_OutputContainsNameAndId()
    {
        WatchCommandGroup.ExecuteAdd(
            _storage, _console,
            "TestWatch", null, null, null, null, null, null);

        var output = _console.GetOutput();
        Assert.Contains("Watch added:", output);
        Assert.Contains("TestWatch", output);
    }

    [Fact]
    public void Add_OutputContainsKeywordsWhenProvided()
    {
        WatchCommandGroup.ExecuteAdd(
            _storage, _console,
            "KW Watch", new[] { "C#", "Python" }, null, null, null, null, null);

        var output = _console.GetOutput();
        Assert.Contains("C#", output);
        Assert.Contains("Python", output);
    }

    [Fact]
    public void Add_OutputContainsLocationWhenProvided()
    {
        WatchCommandGroup.ExecuteAdd(
            _storage, _console,
            "Loc Watch", null, "Toronto", null, null, null, null);

        var output = _console.GetOutput();
        Assert.Contains("Toronto", output);
    }

    // ── List Command Tests ───────────────────────────────────────────────

    [Fact]
    public void List_NoWatches_ShowsEmptyMessage()
    {
        var result = WatchCommandGroup.ExecuteList(_storage, _console);

        Assert.Equal(0, result);
        Assert.Contains("No watches found", _console.GetOutput());
    }

    [Fact]
    public void List_ShowsAllWatches()
    {
        SeedWatches();

        var result = WatchCommandGroup.ExecuteList(_storage, _console);

        Assert.Equal(0, result);
        var output = _console.GetOutput();
        Assert.Contains("Dev Watch", output);
        Assert.Contains("Remote Watch", output);
        Assert.Contains("Total: 2", output);
    }

    [Fact]
    public void List_ShowsTableHeaders()
    {
        SeedWatches();

        WatchCommandGroup.ExecuteList(_storage, _console);

        var output = _console.GetOutput();
        Assert.Contains("Name", output);
        Assert.Contains("Keywords", output);
        Assert.Contains("Location", output);
        Assert.Contains("Last Checked", output);
    }

    [Fact]
    public void List_ShowsNeverForUncheckedWatch()
    {
        var store = new WatchStore();
        store.Watches.Add(new WatchCriteria
        {
            Id = Guid.NewGuid(),
            Name = "New Watch",
            LastCheckedDate = null,
            CreatedDate = DateTime.UtcNow
        });
        _storage.Save("watches.json", store);

        WatchCommandGroup.ExecuteList(_storage, _console);

        Assert.Contains("Never", _console.GetOutput());
    }

    // ── Remove Command Tests ────────────────────────────────────────────

    [Fact]
    public void Remove_ValidId_RemovesWatch()
    {
        SeedWatches();
        var store = _storage.Load<WatchStore>("watches.json");
        var id = store!.Watches[0].Id.ToString();

        var result = WatchCommandGroup.ExecuteRemove(_storage, _console, id[..8]);

        Assert.Equal(0, result);

        store = _storage.Load<WatchStore>("watches.json");
        Assert.Single(store!.Watches);
    }

    [Fact]
    public void Remove_ValidId_OutputContainsConfirmation()
    {
        SeedWatches();
        var store = _storage.Load<WatchStore>("watches.json");
        var id = store!.Watches[0].Id.ToString();
        var name = store.Watches[0].Name;

        WatchCommandGroup.ExecuteRemove(_storage, _console, id[..8]);

        var output = _console.GetOutput();
        Assert.Contains("Watch removed:", output);
        Assert.Contains(name, output);
    }

    [Fact]
    public void Remove_NonexistentId_ReturnsError()
    {
        SeedWatches();

        var result = WatchCommandGroup.ExecuteRemove(_storage, _console, "00000000");

        Assert.Equal(1, result);
        Assert.Contains("not found", _console.GetOutput());
    }

    [Fact]
    public void Remove_FromEmptyStore_ReturnsError()
    {
        var result = WatchCommandGroup.ExecuteRemove(_storage, _console, "abcdef");

        Assert.Equal(1, result);
        Assert.Contains("not found", _console.GetOutput());
    }

    // ── Run Command Tests ───────────────────────────────────────────────

    [Fact]
    public async Task Run_NoWatches_ShowsEmptyMessage()
    {
        var result = await WatchCommandGroup.ExecuteRunAsync(
            _storage, _searchService, _console, null);

        Assert.Equal(0, result);
        Assert.Contains("No watches found", _console.GetOutput());
    }

    [Fact]
    public async Task Run_AllWatches_RunsEach()
    {
        SeedWatches();

        var result = await WatchCommandGroup.ExecuteRunAsync(
            _storage, _searchService, _console, null);

        Assert.Equal(0, result);
        var output = _console.GetOutput();
        Assert.Contains("Dev Watch", output);
        Assert.Contains("Remote Watch", output);
    }

    [Fact]
    public async Task Run_SpecificWatch_RunsOnlyThatOne()
    {
        SeedWatches();
        var store = _storage.Load<WatchStore>("watches.json");
        var id = store!.Watches[0].Id.ToString();

        var result = await WatchCommandGroup.ExecuteRunAsync(
            _storage, _searchService, _console, id[..8]);

        Assert.Equal(0, result);
        var output = _console.GetOutput();
        Assert.Contains("Dev Watch", output);
        Assert.DoesNotContain("Remote Watch", output);
    }

    [Fact]
    public async Task Run_NonexistentId_ReturnsError()
    {
        SeedWatches();

        var result = await WatchCommandGroup.ExecuteRunAsync(
            _storage, _searchService, _console, "00000000");

        Assert.Equal(1, result);
        Assert.Contains("not found", _console.GetOutput());
    }

    [Fact]
    public async Task Run_UpdatesLastCheckedDate()
    {
        SeedWatches();
        var store = _storage.Load<WatchStore>("watches.json");
        Assert.Null(store!.Watches[0].LastCheckedDate);

        await WatchCommandGroup.ExecuteRunAsync(
            _storage, _searchService, _console, null);

        store = _storage.Load<WatchStore>("watches.json");
        Assert.NotNull(store!.Watches[0].LastCheckedDate);
        Assert.NotNull(store.Watches[1].LastCheckedDate);
    }

    [Fact]
    public async Task Run_WithResults_DisplaysPostings()
    {
        SeedSingleWatch();

        _searchService.PostingsToReturn = new List<JobPosting>
        {
            new JobPosting
            {
                Title = "C# Developer",
                Company = "TechCo",
                Location = "Toronto",
                PostedDate = DateTime.UtcNow,
                Url = "https://example.com/job1"
            }
        };

        await WatchCommandGroup.ExecuteRunAsync(
            _storage, _searchService, _console, null);

        var output = _console.GetOutput();
        Assert.Contains("C# Developer", output);
        Assert.Contains("TechCo", output);
        Assert.Contains("1 new posting", output);
    }

    [Fact]
    public async Task Run_FiltersOutOldPostings()
    {
        var store = new WatchStore();
        store.Watches.Add(new WatchCriteria
        {
            Id = Guid.NewGuid(),
            Name = "Filtered Watch",
            Keywords = new List<string> { "C#" },
            CreatedDate = DateTime.UtcNow,
            LastCheckedDate = DateTime.UtcNow.AddHours(-1) // Last checked 1 hour ago
        });
        _storage.Save("watches.json", store);

        _searchService.PostingsToReturn = new List<JobPosting>
        {
            new JobPosting
            {
                Title = "Old Job",
                Company = "OldCo",
                PostedDate = DateTime.UtcNow.AddHours(-2) // Posted 2 hours ago (before last check)
            },
            new JobPosting
            {
                Title = "New Job",
                Company = "NewCo",
                PostedDate = DateTime.UtcNow // Posted now (after last check)
            }
        };

        await WatchCommandGroup.ExecuteRunAsync(
            _storage, _searchService, _console, null);

        var output = _console.GetOutput();
        Assert.Contains("New Job", output);
        Assert.DoesNotContain("Old Job", output);
        Assert.Contains("1 new posting", output);
    }

    [Fact]
    public async Task Run_NoNewPostings_ShowsNoNewMessage()
    {
        SeedSingleWatch();

        // No postings returned by the mock
        await WatchCommandGroup.ExecuteRunAsync(
            _storage, _searchService, _console, null);

        Assert.Contains("No new postings found", _console.GetOutput());
    }

    // ── ConvertToCriteria Tests ──────────────────────────────────────────

    [Fact]
    public void ConvertToCriteria_MapsFieldsCorrectly()
    {
        var watch = new WatchCriteria
        {
            Keywords = new List<string> { "C#", ".NET" },
            Location = "Toronto",
            JobType = "contract",
            RemoteType = "remote",
            MinRate = 100.00m,
            Sources = new List<string> { "LinkedIn" }
        };

        var criteria = WatchCommandGroup.ConvertToCriteria(watch);

        Assert.Equal(new[] { "C#", ".NET" }, criteria.Keywords);
        Assert.Equal("Toronto", criteria.Location);
        Assert.Equal("contract", criteria.Type);
        Assert.Equal("remote", criteria.Remote);
        Assert.Equal(100.00m, criteria.MinRate);
        Assert.Equal(new[] { "LinkedIn" }, criteria.Sources);
    }

    [Fact]
    public void ConvertToCriteria_UsesDefaultsForEmptyFields()
    {
        var watch = new WatchCriteria();

        var criteria = WatchCommandGroup.ConvertToCriteria(watch);

        Assert.Equal("Toronto", criteria.Location);
        Assert.Equal("both", criteria.Type);
        Assert.Equal("any", criteria.Remote);
    }

    // ── Command Group Structure Tests ────────────────────────────────────

    [Fact]
    public void Create_ReturnsCommandWithCorrectName()
    {
        var command = WatchCommandGroup.Create(_storage, _searchService);

        Assert.Equal("watch", command.Name);
    }

    [Fact]
    public void Create_HasFourSubcommands()
    {
        var command = WatchCommandGroup.Create(_storage, _searchService);

        var subcommands = command.Subcommands.ToList();
        Assert.Equal(4, subcommands.Count);
        Assert.Contains(subcommands, c => c.Name == "add");
        Assert.Contains(subcommands, c => c.Name == "list");
        Assert.Contains(subcommands, c => c.Name == "remove");
        Assert.Contains(subcommands, c => c.Name == "run");
    }

    // ── Helpers ──────────────────────────────────────────────────────────

    private void SeedSingleWatch()
    {
        var store = new WatchStore();
        store.Watches.Add(new WatchCriteria
        {
            Id = Guid.NewGuid(),
            Name = "Single Watch",
            Keywords = new List<string> { "C#" },
            Location = "Toronto",
            CreatedDate = DateTime.UtcNow,
            LastCheckedDate = null
        });
        _storage.Save("watches.json", store);
    }

    private void SeedWatches()
    {
        var store = new WatchStore();
        store.Watches.Add(new WatchCriteria
        {
            Id = Guid.NewGuid(),
            Name = "Dev Watch",
            Keywords = new List<string> { "C#", ".NET" },
            Location = "Toronto",
            JobType = "contract",
            CreatedDate = DateTime.UtcNow,
            LastCheckedDate = null
        });
        store.Watches.Add(new WatchCriteria
        {
            Id = Guid.NewGuid(),
            Name = "Remote Watch",
            Keywords = new List<string> { "Python" },
            RemoteType = "remote",
            CreatedDate = DateTime.UtcNow,
            LastCheckedDate = null
        });
        _storage.Save("watches.json", store);
    }
}

/// <summary>
/// Mock IJobSearchService for testing watch run commands.
/// </summary>
internal class MockJobSearchService : IJobSearchService
{
    public List<JobPosting> PostingsToReturn { get; set; } = new();

    public Task<IReadOnlyList<JobPosting>> SearchAsync(SearchCriteria criteria)
    {
        IReadOnlyList<JobPosting> result = PostingsToReturn.AsReadOnly();
        return Task.FromResult(result);
    }
}
