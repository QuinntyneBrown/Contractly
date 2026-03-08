using System.CommandLine;
using System.CommandLine.IO;
using Contractly.Commands.Apply;
using Contractly.Models;
using Contractly.Services;

namespace Contractly.Tests.Apply;

/// <summary>
/// In-memory implementation of IStorageService for testing.
/// </summary>
internal class InMemoryStorageService : IStorageService
{
    private readonly Dictionary<string, object> _store = new();

    public Task<T?> LoadAsync<T>(string fileName) where T : class
    {
        if (_store.TryGetValue(fileName, out var data))
        {
            return Task.FromResult((T?)data);
        }
        return Task.FromResult<T?>(null);
    }

    public Task SaveAsync<T>(T data, string fileName) where T : class
    {
        _store[fileName] = data;
        return Task.CompletedTask;
    }
}

public class ApplyCommandTests
{
    private readonly InMemoryStorageService _storage = new();
    private readonly TestConsole _console = new();

    // ── Add Command Tests ────────────────────────────────────────────────

    [Fact]
    public async Task Add_CreatesApplicationWithRequiredFields()
    {
        var result = await ApplyCommandGroup.ExecuteAddAsync(
            _storage, _console,
            company: "Acme Corp",
            role: "Developer",
            notes: null, url: null, rate: null,
            contactName: null, contactEmail: null);

        Assert.Equal(0, result);

        var store = await _storage.LoadAsync<ApplicationStore>("applications.json");
        Assert.NotNull(store);
        Assert.Single(store!.Applications);

        var app = store.Applications[0];
        Assert.Equal("Acme Corp", app.Company);
        Assert.Equal("Developer", app.Role);
        Assert.Equal(ApplicationStatus.Applied, app.Status);
        Assert.Equal(DateTime.UtcNow.Date, app.DateApplied);
        Assert.NotEqual(Guid.Empty, app.Id);
    }

    [Fact]
    public async Task Add_CreatesApplicationWithAllOptionalFields()
    {
        var result = await ApplyCommandGroup.ExecuteAddAsync(
            _storage, _console,
            company: "BigCo",
            role: "Senior Engineer",
            notes: "Referred by friend",
            url: "https://bigco.com/jobs/42",
            rate: 200.00m,
            contactName: "John Doe",
            contactEmail: "john@bigco.com");

        Assert.Equal(0, result);

        var store = await _storage.LoadAsync<ApplicationStore>("applications.json");
        var app = store!.Applications[0];
        Assert.Equal("Referred by friend", app.Notes);
        Assert.Equal("https://bigco.com/jobs/42", app.Url);
        Assert.Equal(200.00m, app.Rate);
        Assert.Equal("John Doe", app.ContactName);
        Assert.Equal("john@bigco.com", app.ContactEmail);
    }

    [Fact]
    public async Task Add_MultipleApplications_AllPersisted()
    {
        await ApplyCommandGroup.ExecuteAddAsync(
            _storage, _console, "Company A", "Role A",
            null, null, null, null, null);

        await ApplyCommandGroup.ExecuteAddAsync(
            _storage, _console, "Company B", "Role B",
            null, null, null, null, null);

        var store = await _storage.LoadAsync<ApplicationStore>("applications.json");
        Assert.Equal(2, store!.Applications.Count);
    }

    [Fact]
    public async Task Add_OutputContainsCompanyAndRole()
    {
        await ApplyCommandGroup.ExecuteAddAsync(
            _storage, _console,
            "TestCorp", "Tester",
            null, null, null, null, null);

        var output = _console.Out.ToString()!;
        Assert.Contains("TestCorp", output);
        Assert.Contains("Tester", output);
        Assert.Contains("Applied", output);
    }

    // ── List Command Tests ───────────────────────────────────────────────

    [Fact]
    public async Task List_NoApplications_ShowsEmptyMessage()
    {
        var result = await ApplyCommandGroup.ExecuteListAsync(
            _storage, _console, null, null, null);

        Assert.Equal(0, result);
        Assert.Contains("No applications found", _console.Out.ToString()!);
    }

    [Fact]
    public async Task List_ShowsAllApplications()
    {
        await SeedApplications();

        var result = await ApplyCommandGroup.ExecuteListAsync(
            _storage, _console, null, null, null);

        Assert.Equal(0, result);
        var output = _console.Out.ToString()!;
        Assert.Contains("Acme Corp", output);
        Assert.Contains("Beta Inc", output);
        Assert.Contains("Total: 3", output);
    }

    [Fact]
    public async Task List_FilterByStatus_ReturnsMatching()
    {
        await SeedApplications();

        var result = await ApplyCommandGroup.ExecuteListAsync(
            _storage, _console, "Interviewing", null, null);

        Assert.Equal(0, result);
        var output = _console.Out.ToString()!;
        Assert.Contains("Beta Inc", output);
        Assert.Contains("Total: 1", output);
    }

    [Fact]
    public async Task List_FilterByInvalidStatus_ReturnsError()
    {
        var result = await ApplyCommandGroup.ExecuteListAsync(
            _storage, _console, "InvalidStatus", null, null);

        Assert.Equal(1, result);
        Assert.Contains("Invalid status", _console.Out.ToString()!);
    }

    [Fact]
    public async Task List_FilterByCompany_ReturnsMatching()
    {
        await SeedApplications();

        var result = await ApplyCommandGroup.ExecuteListAsync(
            _storage, _console, null, "acme", null);

        Assert.Equal(0, result);
        var output = _console.Out.ToString()!;
        Assert.Contains("Acme Corp", output);
        Assert.Contains("Total: 1", output);
    }

    [Fact]
    public async Task List_FilterBySince_ReturnsMatchingDates()
    {
        await SeedApplications();

        var result = await ApplyCommandGroup.ExecuteListAsync(
            _storage, _console, null, null, DateTime.UtcNow.Date);

        Assert.Equal(0, result);
        var output = _console.Out.ToString()!;
        // Only today's applications should show
        Assert.Contains("Total:", output);
    }

    // ── Update Command Tests ────────────────────────────────────────────

    [Fact]
    public async Task Update_ValidIdAndStatus_UpdatesApplication()
    {
        await SeedSingleApplication();
        var store = await _storage.LoadAsync<ApplicationStore>("applications.json");
        var id = store!.Applications[0].Id.ToString();

        var result = await ApplyCommandGroup.ExecuteUpdateAsync(
            _storage, _console, id[..8], "Interviewing", null);

        Assert.Equal(0, result);

        store = await _storage.LoadAsync<ApplicationStore>("applications.json");
        Assert.Equal(ApplicationStatus.Interviewing, store!.Applications[0].Status);
    }

    [Fact]
    public async Task Update_InvalidStatus_ReturnsError()
    {
        await SeedSingleApplication();
        var store = await _storage.LoadAsync<ApplicationStore>("applications.json");
        var id = store!.Applications[0].Id.ToString();

        var result = await ApplyCommandGroup.ExecuteUpdateAsync(
            _storage, _console, id[..8], "Bogus", null);

        Assert.Equal(1, result);
        Assert.Contains("Invalid status", _console.Out.ToString()!);
    }

    [Fact]
    public async Task Update_NonexistentId_ReturnsError()
    {
        await SeedSingleApplication();

        var result = await ApplyCommandGroup.ExecuteUpdateAsync(
            _storage, _console, "00000000", "Interviewing", null);

        Assert.Equal(1, result);
        Assert.Contains("not found", _console.Out.ToString()!);
    }

    [Fact]
    public async Task Update_WithNotes_AppendsNotes()
    {
        await SeedSingleApplication();
        var store = await _storage.LoadAsync<ApplicationStore>("applications.json");
        var id = store!.Applications[0].Id.ToString();

        // First update with notes
        await ApplyCommandGroup.ExecuteUpdateAsync(
            _storage, _console, id[..8], "Interviewing", "First round done");

        store = await _storage.LoadAsync<ApplicationStore>("applications.json");
        Assert.Equal("Initial notes" + Environment.NewLine + "First round done",
            store!.Applications[0].Notes);
    }

    [Fact]
    public async Task Update_WithNotes_WhenNoExistingNotes_SetsNotes()
    {
        // Seed an application with no notes
        var store = new ApplicationStore();
        store.Applications.Add(new Application
        {
            Id = Guid.NewGuid(),
            Company = "NoCorp",
            Role = "Dev",
            DateApplied = DateTime.UtcNow.Date,
            Status = ApplicationStatus.Applied,
            Notes = null
        });
        await _storage.SaveAsync(store, "applications.json");

        var id = store.Applications[0].Id.ToString();

        await ApplyCommandGroup.ExecuteUpdateAsync(
            _storage, _console, id[..8], "Interviewing", "New note");

        store = await _storage.LoadAsync<ApplicationStore>("applications.json");
        Assert.Equal("New note", store!.Applications[0].Notes);
    }

    // ── Stats Command Tests ─────────────────────────────────────────────

    [Fact]
    public async Task Stats_NoApplications_ShowsEmptyMessage()
    {
        var result = await ApplyCommandGroup.ExecuteStatsAsync(_storage, _console);

        Assert.Equal(0, result);
        Assert.Contains("No applications tracked", _console.Out.ToString()!);
    }

    [Fact]
    public async Task Stats_ShowsTotalCount()
    {
        await SeedApplications();

        var result = await ApplyCommandGroup.ExecuteStatsAsync(_storage, _console);

        Assert.Equal(0, result);
        var output = _console.Out.ToString()!;
        Assert.Contains("Total applications:", output);
        Assert.Contains("3", output);
    }

    [Fact]
    public async Task Stats_ShowsStatusBreakdown()
    {
        await SeedApplications();

        await ApplyCommandGroup.ExecuteStatsAsync(_storage, _console);

        var output = _console.Out.ToString()!;
        Assert.Contains("By Status:", output);
        Assert.Contains("Applied", output);
        Assert.Contains("Interviewing", output);
    }

    [Fact]
    public async Task Stats_ShowsSuccessRate()
    {
        // Create apps with decided statuses
        var store = new ApplicationStore();
        store.Applications.Add(new Application
        {
            Id = Guid.NewGuid(), Company = "A", Role = "R",
            DateApplied = DateTime.UtcNow.Date,
            Status = ApplicationStatus.Offered
        });
        store.Applications.Add(new Application
        {
            Id = Guid.NewGuid(), Company = "B", Role = "R",
            DateApplied = DateTime.UtcNow.Date,
            Status = ApplicationStatus.Rejected
        });
        store.Applications.Add(new Application
        {
            Id = Guid.NewGuid(), Company = "C", Role = "R",
            DateApplied = DateTime.UtcNow.Date,
            Status = ApplicationStatus.Rejected
        });
        await _storage.SaveAsync(store, "applications.json");

        await ApplyCommandGroup.ExecuteStatsAsync(_storage, _console);

        var output = _console.Out.ToString()!;
        Assert.Contains("Success rate:", output);
        Assert.Contains("33.3%", output);
        Assert.Contains("1/3", output);
    }

    [Fact]
    public async Task Stats_ShowsThisWeekAndMonth()
    {
        await SeedApplications();

        await ApplyCommandGroup.ExecuteStatsAsync(_storage, _console);

        var output = _console.Out.ToString()!;
        Assert.Contains("This week:", output);
        Assert.Contains("This month:", output);
    }

    // ── Command Group Structure Tests ────────────────────────────────────

    [Fact]
    public void Create_ReturnsCommandWithCorrectName()
    {
        var command = ApplyCommandGroup.Create(_storage);

        Assert.Equal("apply", command.Name);
    }

    [Fact]
    public void Create_HasFourSubcommands()
    {
        var command = ApplyCommandGroup.Create(_storage);

        var subcommands = command.Subcommands.ToList();
        Assert.Equal(4, subcommands.Count);
        Assert.Contains(subcommands, c => c.Name == "add");
        Assert.Contains(subcommands, c => c.Name == "list");
        Assert.Contains(subcommands, c => c.Name == "update");
        Assert.Contains(subcommands, c => c.Name == "stats");
    }

    // ── Helpers ──────────────────────────────────────────────────────────

    private async Task SeedSingleApplication()
    {
        var store = new ApplicationStore();
        store.Applications.Add(new Application
        {
            Id = Guid.NewGuid(),
            Company = "TestCo",
            Role = "Developer",
            DateApplied = DateTime.UtcNow.Date,
            Status = ApplicationStatus.Applied,
            Notes = "Initial notes"
        });
        await _storage.SaveAsync(store, "applications.json");
    }

    private async Task SeedApplications()
    {
        var store = new ApplicationStore();
        store.Applications.Add(new Application
        {
            Id = Guid.NewGuid(),
            Company = "Acme Corp",
            Role = "Developer",
            DateApplied = DateTime.UtcNow.Date,
            Status = ApplicationStatus.Applied
        });
        store.Applications.Add(new Application
        {
            Id = Guid.NewGuid(),
            Company = "Beta Inc",
            Role = "Senior Engineer",
            DateApplied = DateTime.UtcNow.Date.AddDays(-1),
            Status = ApplicationStatus.Interviewing
        });
        store.Applications.Add(new Application
        {
            Id = Guid.NewGuid(),
            Company = "Gamma LLC",
            Role = "Architect",
            DateApplied = DateTime.UtcNow.Date.AddDays(-30),
            Status = ApplicationStatus.Rejected
        });
        await _storage.SaveAsync(store, "applications.json");
    }
}
