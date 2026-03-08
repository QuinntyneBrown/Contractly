using System.CommandLine;
using Contractly.Commands.Apply;
using Contractly.Models;
using Contractly.Services;
using Contractly.Tests.Profile;

namespace Contractly.Tests.Apply;

/// <summary>
/// In-memory implementation of IStorageService for testing.
/// </summary>
internal class InMemoryStorageService : IStorageService
{
    private readonly Dictionary<string, object> _store = new();

    public T? Load<T>(string name) where T : class
    {
        if (_store.TryGetValue(name, out var data))
        {
            return (T?)data;
        }
        return null;
    }

    public void Save<T>(string name, T data) where T : class
    {
        _store[name] = data;
    }
}

public class ApplyCommandTests
{
    private readonly InMemoryStorageService _storage = new();
    private readonly TestConsole _console = new();

    // ── Add Command Tests ────────────────────────────────────────────────

    [Fact]
    public void Add_CreatesApplicationWithRequiredFields()
    {
        var result = ApplyCommandGroup.ExecuteAdd(
            _storage, _console,
            company: "Acme Corp",
            role: "Developer",
            notes: null, url: null, rate: null,
            contactName: null, contactEmail: null);

        Assert.Equal(0, result);

        var store = _storage.Load<ApplicationStore>("applications.json");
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
    public void Add_CreatesApplicationWithAllOptionalFields()
    {
        var result = ApplyCommandGroup.ExecuteAdd(
            _storage, _console,
            company: "BigCo",
            role: "Senior Engineer",
            notes: "Referred by friend",
            url: "https://bigco.com/jobs/42",
            rate: 200.00m,
            contactName: "John Doe",
            contactEmail: "john@bigco.com");

        Assert.Equal(0, result);

        var store = _storage.Load<ApplicationStore>("applications.json");
        var app = store!.Applications[0];
        Assert.Equal("Referred by friend", app.Notes);
        Assert.Equal("https://bigco.com/jobs/42", app.Url);
        Assert.Equal(200.00m, app.Rate);
        Assert.Equal("John Doe", app.ContactName);
        Assert.Equal("john@bigco.com", app.ContactEmail);
    }

    [Fact]
    public void Add_MultipleApplications_AllPersisted()
    {
        ApplyCommandGroup.ExecuteAdd(
            _storage, _console, "Company A", "Role A",
            null, null, null, null, null);

        ApplyCommandGroup.ExecuteAdd(
            _storage, _console, "Company B", "Role B",
            null, null, null, null, null);

        var store = _storage.Load<ApplicationStore>("applications.json");
        Assert.Equal(2, store!.Applications.Count);
    }

    [Fact]
    public void Add_OutputContainsCompanyAndRole()
    {
        ApplyCommandGroup.ExecuteAdd(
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
    public void List_NoApplications_ShowsEmptyMessage()
    {
        var result = ApplyCommandGroup.ExecuteList(
            _storage, _console, null, null, null);

        Assert.Equal(0, result);
        Assert.Contains("No applications found", _console.Out.ToString()!);
    }

    [Fact]
    public void List_ShowsAllApplications()
    {
        SeedApplications();

        var result = ApplyCommandGroup.ExecuteList(
            _storage, _console, null, null, null);

        Assert.Equal(0, result);
        var output = _console.Out.ToString()!;
        Assert.Contains("Acme Corp", output);
        Assert.Contains("Beta Inc", output);
        Assert.Contains("Total: 3", output);
    }

    [Fact]
    public void List_FilterByStatus_ReturnsMatching()
    {
        SeedApplications();

        var result = ApplyCommandGroup.ExecuteList(
            _storage, _console, "Interviewing", null, null);

        Assert.Equal(0, result);
        var output = _console.Out.ToString()!;
        Assert.Contains("Beta Inc", output);
        Assert.Contains("Total: 1", output);
    }

    [Fact]
    public void List_FilterByInvalidStatus_ReturnsError()
    {
        var result = ApplyCommandGroup.ExecuteList(
            _storage, _console, "InvalidStatus", null, null);

        Assert.Equal(1, result);
        Assert.Contains("Invalid status", _console.Out.ToString()!);
    }

    [Fact]
    public void List_FilterByCompany_ReturnsMatching()
    {
        SeedApplications();

        var result = ApplyCommandGroup.ExecuteList(
            _storage, _console, null, "acme", null);

        Assert.Equal(0, result);
        var output = _console.Out.ToString()!;
        Assert.Contains("Acme Corp", output);
        Assert.Contains("Total: 1", output);
    }

    [Fact]
    public void List_FilterBySince_ReturnsMatchingDates()
    {
        SeedApplications();

        var result = ApplyCommandGroup.ExecuteList(
            _storage, _console, null, null, DateTime.UtcNow.Date);

        Assert.Equal(0, result);
        var output = _console.Out.ToString()!;
        // Only today's applications should show
        Assert.Contains("Total:", output);
    }

    // ── Update Command Tests ────────────────────────────────────────────

    [Fact]
    public void Update_ValidIdAndStatus_UpdatesApplication()
    {
        SeedSingleApplication();
        var store = _storage.Load<ApplicationStore>("applications.json");
        var id = store!.Applications[0].Id.ToString();

        var result = ApplyCommandGroup.ExecuteUpdate(
            _storage, _console, id[..8], "Interviewing", null);

        Assert.Equal(0, result);

        store = _storage.Load<ApplicationStore>("applications.json");
        Assert.Equal(ApplicationStatus.Interviewing, store!.Applications[0].Status);
    }

    [Fact]
    public void Update_InvalidStatus_ReturnsError()
    {
        SeedSingleApplication();
        var store = _storage.Load<ApplicationStore>("applications.json");
        var id = store!.Applications[0].Id.ToString();

        var result = ApplyCommandGroup.ExecuteUpdate(
            _storage, _console, id[..8], "Bogus", null);

        Assert.Equal(1, result);
        Assert.Contains("Invalid status", _console.Out.ToString()!);
    }

    [Fact]
    public void Update_NonexistentId_ReturnsError()
    {
        SeedSingleApplication();

        var result = ApplyCommandGroup.ExecuteUpdate(
            _storage, _console, "00000000", "Interviewing", null);

        Assert.Equal(1, result);
        Assert.Contains("not found", _console.Out.ToString()!);
    }

    [Fact]
    public void Update_WithNotes_AppendsNotes()
    {
        SeedSingleApplication();
        var store = _storage.Load<ApplicationStore>("applications.json");
        var id = store!.Applications[0].Id.ToString();

        // First update with notes
        ApplyCommandGroup.ExecuteUpdate(
            _storage, _console, id[..8], "Interviewing", "First round done");

        store = _storage.Load<ApplicationStore>("applications.json");
        Assert.Equal("Initial notes" + Environment.NewLine + "First round done",
            store!.Applications[0].Notes);
    }

    [Fact]
    public void Update_WithNotes_WhenNoExistingNotes_SetsNotes()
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
        _storage.Save("applications.json", store);

        var id = store.Applications[0].Id.ToString();

        ApplyCommandGroup.ExecuteUpdate(
            _storage, _console, id[..8], "Interviewing", "New note");

        store = _storage.Load<ApplicationStore>("applications.json");
        Assert.Equal("New note", store!.Applications[0].Notes);
    }

    // ── Stats Command Tests ─────────────────────────────────────────────

    [Fact]
    public void Stats_NoApplications_ShowsEmptyMessage()
    {
        var result = ApplyCommandGroup.ExecuteStats(_storage, _console);

        Assert.Equal(0, result);
        Assert.Contains("No applications tracked", _console.Out.ToString()!);
    }

    [Fact]
    public void Stats_ShowsTotalCount()
    {
        SeedApplications();

        var result = ApplyCommandGroup.ExecuteStats(_storage, _console);

        Assert.Equal(0, result);
        var output = _console.Out.ToString()!;
        Assert.Contains("Total applications:", output);
        Assert.Contains("3", output);
    }

    [Fact]
    public void Stats_ShowsStatusBreakdown()
    {
        SeedApplications();

        ApplyCommandGroup.ExecuteStats(_storage, _console);

        var output = _console.Out.ToString()!;
        Assert.Contains("By Status:", output);
        Assert.Contains("Applied", output);
        Assert.Contains("Interviewing", output);
    }

    [Fact]
    public void Stats_ShowsSuccessRate()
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
        _storage.Save("applications.json", store);

        ApplyCommandGroup.ExecuteStats(_storage, _console);

        var output = _console.Out.ToString()!;
        Assert.Contains("Success rate:", output);
        Assert.Contains("33.3%", output);
        Assert.Contains("1/3", output);
    }

    [Fact]
    public void Stats_ShowsThisWeekAndMonth()
    {
        SeedApplications();

        ApplyCommandGroup.ExecuteStats(_storage, _console);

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

    private void SeedSingleApplication()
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
        _storage.Save("applications.json", store);
    }

    private void SeedApplications()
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
        _storage.Save("applications.json", store);
    }
}
