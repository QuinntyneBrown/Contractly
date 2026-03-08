using System.CommandLine;
using System.CommandLine.Invocation;
using Contractly.Models;
using Contractly.Services;

namespace Contractly.Commands.Apply;

/// <summary>
/// Builds the "apply" command group with subcommands: add, list, update, stats.
/// </summary>
public static class ApplyCommandGroup
{
    private const string StorageFileName = "applications.json";

    public static Command Create(IStorageService storage)
    {
        var command = new Command("apply", "Track job and contract applications");

        command.AddCommand(CreateAddCommand(storage));
        command.AddCommand(CreateListCommand(storage));
        command.AddCommand(CreateUpdateCommand(storage));
        command.AddCommand(CreateStatsCommand(storage));

        return command;
    }

    // ── Add ──────────────────────────────────────────────────────────────

    private static Command CreateAddCommand(IStorageService storage)
    {
        var companyOption = new Option<string>("--company", "Company name") { IsRequired = true };
        var roleOption = new Option<string>("--role", "Role / position title") { IsRequired = true };
        var notesOption = new Option<string?>("--notes", "Optional notes");
        var urlOption = new Option<string?>("--url", "Job posting URL");
        var rateOption = new Option<decimal?>("--rate", "Proposed rate");
        var contactNameOption = new Option<string?>("--contact-name", "Contact person name");
        var contactEmailOption = new Option<string?>("--contact-email", "Contact person email");

        var command = new Command("add", "Add a new application")
        {
            companyOption,
            roleOption,
            notesOption,
            urlOption,
            rateOption,
            contactNameOption,
            contactEmailOption
        };

        command.SetHandler((InvocationContext ctx) =>
        {
            var company = ctx.ParseResult.GetValueForOption(companyOption)!;
            var role = ctx.ParseResult.GetValueForOption(roleOption)!;
            var notes = ctx.ParseResult.GetValueForOption(notesOption);
            var url = ctx.ParseResult.GetValueForOption(urlOption);
            var rate = ctx.ParseResult.GetValueForOption(rateOption);
            var contactName = ctx.ParseResult.GetValueForOption(contactNameOption);
            var contactEmail = ctx.ParseResult.GetValueForOption(contactEmailOption);

            var result = ExecuteAdd(
                storage, ctx.Console,
                company, role, notes, url, rate, contactName, contactEmail);

            ctx.ExitCode = result;
        });

        return command;
    }

    internal static int ExecuteAdd(
        IStorageService storage,
        IConsole console,
        string company,
        string role,
        string? notes,
        string? url,
        decimal? rate,
        string? contactName,
        string? contactEmail)
    {
        var store = storage.Load<ApplicationStore>(StorageFileName)
                    ?? new ApplicationStore();

        var application = new Application
        {
            Id = Guid.NewGuid(),
            Company = company,
            Role = role,
            DateApplied = DateTime.UtcNow.Date,
            Status = ApplicationStatus.Applied,
            Notes = notes,
            Url = url,
            Rate = rate,
            ContactName = contactName,
            ContactEmail = contactEmail
        };

        store.Applications.Add(application);
        storage.Save(StorageFileName, store);

        console.WriteLine($"Application added: {application.Id}");
        console.WriteLine($"  Company: {company}");
        console.WriteLine($"  Role:    {role}");
        console.WriteLine($"  Status:  {application.Status}");

        return 0;
    }

    // ── List ─────────────────────────────────────────────────────────────

    private static Command CreateListCommand(IStorageService storage)
    {
        var statusOption = new Option<string?>("--status", "Filter by status (Applied, Interviewing, Offered, Rejected, Accepted)");
        var companyOption = new Option<string?>("--company", "Filter by company name (case-insensitive contains)");
        var sinceOption = new Option<DateTime?>("--since", "Show applications since this date (yyyy-MM-dd)");

        var command = new Command("list", "List applications")
        {
            statusOption,
            companyOption,
            sinceOption
        };

        command.SetHandler((InvocationContext ctx) =>
        {
            var status = ctx.ParseResult.GetValueForOption(statusOption);
            var company = ctx.ParseResult.GetValueForOption(companyOption);
            var since = ctx.ParseResult.GetValueForOption(sinceOption);

            var result = ExecuteList(storage, ctx.Console, status, company, since);
            ctx.ExitCode = result;
        });

        return command;
    }

    internal static int ExecuteList(
        IStorageService storage,
        IConsole console,
        string? statusFilter,
        string? companyFilter,
        DateTime? sinceFilter)
    {
        var store = storage.Load<ApplicationStore>(StorageFileName)
                    ?? new ApplicationStore();

        IEnumerable<Application> apps = store.Applications;

        if (!string.IsNullOrWhiteSpace(statusFilter))
        {
            if (!Enum.TryParse<ApplicationStatus>(statusFilter, ignoreCase: true, out var parsed))
            {
                console.WriteLine($"Invalid status: {statusFilter}. Valid values: {string.Join(", ", Enum.GetNames<ApplicationStatus>())}");
                return 1;
            }
            apps = apps.Where(a => a.Status == parsed);
        }

        if (!string.IsNullOrWhiteSpace(companyFilter))
        {
            apps = apps.Where(a =>
                a.Company.Contains(companyFilter, StringComparison.OrdinalIgnoreCase));
        }

        if (sinceFilter.HasValue)
        {
            apps = apps.Where(a => a.DateApplied >= sinceFilter.Value);
        }

        var sorted = apps.OrderByDescending(a => a.DateApplied).ToList();

        if (sorted.Count == 0)
        {
            console.WriteLine("No applications found.");
            return 0;
        }

        // Table header
        console.WriteLine(FormatRow("ID", "Company", "Role", "Status", "Date Applied"));
        console.WriteLine(new string('-', 110));

        foreach (var app in sorted)
        {
            console.WriteLine(FormatRow(
                app.Id.ToString()[..8],
                Truncate(app.Company, 20),
                Truncate(app.Role, 25),
                app.Status.ToString(),
                app.DateApplied.ToString("yyyy-MM-dd")));
        }

        console.WriteLine($"\nTotal: {sorted.Count} application(s)");
        return 0;
    }

    private static string FormatRow(string id, string company, string role, string status, string date)
    {
        return $"{id,-10} {company,-22} {role,-27} {status,-14} {date,-12}";
    }

    private static string Truncate(string value, int maxLength)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;
        return value.Length <= maxLength ? value : value[..(maxLength - 3)] + "...";
    }

    // ── Update ───────────────────────────────────────────────────────────

    private static Command CreateUpdateCommand(IStorageService storage)
    {
        var idArgument = new Argument<string>("id", "Application ID (full or partial)");
        var statusOption = new Option<string>("--status", "New status") { IsRequired = true };
        var notesOption = new Option<string?>("--notes", "Append notes");

        var command = new Command("update", "Update an application's status")
        {
            idArgument,
            statusOption,
            notesOption
        };

        command.SetHandler((InvocationContext ctx) =>
        {
            var id = ctx.ParseResult.GetValueForArgument(idArgument);
            var status = ctx.ParseResult.GetValueForOption(statusOption)!;
            var notes = ctx.ParseResult.GetValueForOption(notesOption);

            var result = ExecuteUpdate(storage, ctx.Console, id, status, notes);
            ctx.ExitCode = result;
        });

        return command;
    }

    internal static int ExecuteUpdate(
        IStorageService storage,
        IConsole console,
        string id,
        string status,
        string? notes)
    {
        if (!Enum.TryParse<ApplicationStatus>(status, ignoreCase: true, out var parsedStatus))
        {
            console.WriteLine($"Invalid status: {status}. Valid values: {string.Join(", ", Enum.GetNames<ApplicationStatus>())}");
            return 1;
        }

        var store = storage.Load<ApplicationStore>(StorageFileName)
                    ?? new ApplicationStore();

        var app = store.Applications.FirstOrDefault(a =>
            a.Id.ToString().StartsWith(id, StringComparison.OrdinalIgnoreCase));

        if (app is null)
        {
            console.WriteLine($"Application not found with ID starting with: {id}");
            return 1;
        }

        app.Status = parsedStatus;

        if (!string.IsNullOrWhiteSpace(notes))
        {
            app.Notes = string.IsNullOrWhiteSpace(app.Notes)
                ? notes
                : app.Notes + Environment.NewLine + notes;
        }

        storage.Save(StorageFileName, store);

        console.WriteLine($"Updated application {app.Id}:");
        console.WriteLine($"  Company: {app.Company}");
        console.WriteLine($"  Role:    {app.Role}");
        console.WriteLine($"  Status:  {app.Status}");

        return 0;
    }

    // ── Stats ────────────────────────────────────────────────────────────

    private static Command CreateStatsCommand(IStorageService storage)
    {
        var command = new Command("stats", "Show application statistics");

        command.SetHandler((InvocationContext ctx) =>
        {
            var result = ExecuteStats(storage, ctx.Console);
            ctx.ExitCode = result;
        });

        return command;
    }

    internal static int ExecuteStats(
        IStorageService storage,
        IConsole console)
    {
        var store = storage.Load<ApplicationStore>(StorageFileName)
                    ?? new ApplicationStore();

        var apps = store.Applications;

        if (apps.Count == 0)
        {
            console.WriteLine("No applications tracked yet.");
            return 0;
        }

        var today = DateTime.UtcNow.Date;
        var startOfWeek = today.AddDays(-(int)today.DayOfWeek);
        var startOfMonth = new DateTime(today.Year, today.Month, 1);

        var thisWeek = apps.Count(a => a.DateApplied >= startOfWeek);
        var thisMonth = apps.Count(a => a.DateApplied >= startOfMonth);

        var totalDecided = apps.Count(a =>
            a.Status is ApplicationStatus.Offered
                     or ApplicationStatus.Accepted
                     or ApplicationStatus.Rejected);

        var totalPositive = apps.Count(a =>
            a.Status is ApplicationStatus.Offered
                     or ApplicationStatus.Accepted);

        var successRate = totalDecided > 0
            ? (double)totalPositive / totalDecided * 100.0
            : 0.0;

        console.WriteLine("=== Application Statistics ===");
        console.WriteLine($"Total applications:    {apps.Count}");
        console.WriteLine("");
        console.WriteLine("By Status:");

        foreach (var status in Enum.GetValues<ApplicationStatus>())
        {
            var count = apps.Count(a => a.Status == status);
            console.WriteLine($"  {status,-14} {count}");
        }

        console.WriteLine("");
        console.WriteLine($"This week:             {thisWeek}");
        console.WriteLine($"This month:            {thisMonth}");
        console.WriteLine($"Success rate:          {successRate:F1}% ({totalPositive}/{totalDecided} decided)");

        return 0;
    }
}
