using System.CommandLine;
using System.CommandLine.Invocation;
using Contractly.Models;
using Contractly.Services;

namespace Contractly.Commands.Watch;

/// <summary>
/// Builds the "watch" command group with subcommands: add, list, remove, run.
/// </summary>
public static class WatchCommandGroup
{
    private const string StorageFileName = "watches.json";

    public static Command Create(IStorageService storage, IJobSearchService searchService)
    {
        var command = new Command("watch", "Watch for contract changes");

        command.AddCommand(CreateAddCommand(storage));
        command.AddCommand(CreateListCommand(storage));
        command.AddCommand(CreateRemoveCommand(storage));
        command.AddCommand(CreateRunCommand(storage, searchService));

        return command;
    }

    // ── Add ──────────────────────────────────────────────────────────────

    public static readonly Option<string> NameOption =
        new("--name", "Name for this watch") { IsRequired = true };

    public static readonly Option<string[]?> KeywordsOption =
        new("--keywords", "Keywords to search for");

    public static readonly Option<string?> LocationOption =
        new("--location", "Job location");

    public static readonly Option<string?> TypeOption =
        new("--type", "Job type (contract, permanent, both)");

    public static readonly Option<string?> RemoteOption =
        new("--remote", "Remote preference (remote, hybrid, onsite, any)");

    public static readonly Option<decimal?> MinRateOption =
        new("--min-rate", "Minimum rate");

    public static readonly Option<string[]?> SourceOption =
        new("--source", "Job sources to search");

    private static Command CreateAddCommand(IStorageService storage)
    {
        var command = new Command("add", "Add a new watch")
        {
            NameOption,
            KeywordsOption,
            LocationOption,
            TypeOption,
            RemoteOption,
            MinRateOption,
            SourceOption
        };

        command.SetHandler((InvocationContext ctx) =>
        {
            var name = ctx.ParseResult.GetValueForOption(NameOption)!;
            var keywords = ctx.ParseResult.GetValueForOption(KeywordsOption);
            var location = ctx.ParseResult.GetValueForOption(LocationOption);
            var type = ctx.ParseResult.GetValueForOption(TypeOption);
            var remote = ctx.ParseResult.GetValueForOption(RemoteOption);
            var minRate = ctx.ParseResult.GetValueForOption(MinRateOption);
            var source = ctx.ParseResult.GetValueForOption(SourceOption);

            ctx.ExitCode = ExecuteAdd(storage, ctx.Console,
                name, keywords, location, type, remote, minRate, source);
        });

        return command;
    }

    public static int ExecuteAdd(
        IStorageService storage,
        IConsole console,
        string name,
        string[]? keywords,
        string? location,
        string? type,
        string? remote,
        decimal? minRate,
        string[]? sources)
    {
        var store = storage.Load<WatchStore>(StorageFileName)
                    ?? new WatchStore();

        var watch = new WatchCriteria
        {
            Id = Guid.NewGuid(),
            Name = name,
            Keywords = keywords?.ToList() ?? new List<string>(),
            Location = location ?? string.Empty,
            JobType = type ?? string.Empty,
            RemoteType = remote ?? string.Empty,
            MinRate = minRate,
            Sources = sources?.ToList() ?? new List<string>(),
            CreatedDate = DateTime.UtcNow,
            LastCheckedDate = null
        };

        store.Watches.Add(watch);
        storage.Save(StorageFileName, store);

        console.WriteLine($"Watch added: {watch.Id}");
        console.WriteLine($"  Name:     {watch.Name}");
        if (watch.Keywords.Count > 0)
            console.WriteLine($"  Keywords: {string.Join(", ", watch.Keywords)}");
        if (!string.IsNullOrEmpty(watch.Location))
            console.WriteLine($"  Location: {watch.Location}");

        return 0;
    }

    // ── List ─────────────────────────────────────────────────────────────

    private static Command CreateListCommand(IStorageService storage)
    {
        var command = new Command("list", "List all saved watches");

        command.SetHandler((InvocationContext ctx) =>
        {
            ctx.ExitCode = ExecuteList(storage, ctx.Console);
        });

        return command;
    }

    public static int ExecuteList(
        IStorageService storage,
        IConsole console)
    {
        var store = storage.Load<WatchStore>(StorageFileName)
                    ?? new WatchStore();

        if (store.Watches.Count == 0)
        {
            console.WriteLine("No watches found.");
            return 0;
        }

        // Table header
        console.WriteLine(FormatListRow("ID", "Name", "Keywords", "Location", "Last Checked"));
        console.WriteLine(new string('-', 110));

        foreach (var watch in store.Watches)
        {
            var keywordsStr = watch.Keywords.Count > 0
                ? string.Join(", ", watch.Keywords)
                : "(none)";

            var lastChecked = watch.LastCheckedDate.HasValue
                ? watch.LastCheckedDate.Value.ToString("yyyy-MM-dd HH:mm")
                : "Never";

            console.WriteLine(FormatListRow(
                watch.Id.ToString()[..8],
                Truncate(watch.Name, 20),
                Truncate(keywordsStr, 25),
                Truncate(string.IsNullOrEmpty(watch.Location) ? "(any)" : watch.Location, 18),
                lastChecked));
        }

        console.WriteLine($"\nTotal: {store.Watches.Count} watch(es)");
        return 0;
    }

    private static string FormatListRow(string id, string name, string keywords, string location, string lastChecked)
    {
        return $"{id,-10} {name,-22} {keywords,-27} {location,-20} {lastChecked,-16}";
    }

    private static string Truncate(string value, int maxLength)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;
        return value.Length <= maxLength ? value : value[..(maxLength - 3)] + "...";
    }

    // ── Remove ───────────────────────────────────────────────────────────

    private static Command CreateRemoveCommand(IStorageService storage)
    {
        var idArgument = new Argument<string>("id", "Watch ID (full or partial)");

        var command = new Command("remove", "Remove a saved watch")
        {
            idArgument
        };

        command.SetHandler((InvocationContext ctx) =>
        {
            var id = ctx.ParseResult.GetValueForArgument(idArgument);
            ctx.ExitCode = ExecuteRemove(storage, ctx.Console, id);
        });

        return command;
    }

    public static int ExecuteRemove(
        IStorageService storage,
        IConsole console,
        string id)
    {
        var store = storage.Load<WatchStore>(StorageFileName)
                    ?? new WatchStore();

        var watch = store.Watches.FirstOrDefault(w =>
            w.Id.ToString().StartsWith(id, StringComparison.OrdinalIgnoreCase));

        if (watch is null)
        {
            console.WriteLine($"Watch not found with ID starting with: {id}");
            return 1;
        }

        store.Watches.Remove(watch);
        storage.Save(StorageFileName, store);

        console.WriteLine($"Watch removed: {watch.Id}");
        console.WriteLine($"  Name: {watch.Name}");

        return 0;
    }

    // ── Run ──────────────────────────────────────────────────────────────

    private static Command CreateRunCommand(IStorageService storage, IJobSearchService searchService)
    {
        var idArgument = new Argument<string?>("id", () => null, "Watch ID to run (optional, runs all if omitted)");

        var command = new Command("run", "Run saved watches to find new postings")
        {
            idArgument
        };

        command.SetHandler(async (InvocationContext ctx) =>
        {
            var id = ctx.ParseResult.GetValueForArgument(idArgument);
            ctx.ExitCode = await ExecuteRunAsync(storage, searchService, ctx.Console, id);
        });

        return command;
    }

    public static async Task<int> ExecuteRunAsync(
        IStorageService storage,
        IJobSearchService searchService,
        IConsole console,
        string? id)
    {
        var store = storage.Load<WatchStore>(StorageFileName)
                    ?? new WatchStore();

        if (store.Watches.Count == 0)
        {
            console.WriteLine("No watches found. Use 'watch add' to create one.");
            return 0;
        }

        List<WatchCriteria> watchesToRun;

        if (!string.IsNullOrEmpty(id))
        {
            var watch = store.Watches.FirstOrDefault(w =>
                w.Id.ToString().StartsWith(id, StringComparison.OrdinalIgnoreCase));

            if (watch is null)
            {
                console.WriteLine($"Watch not found with ID starting with: {id}");
                return 1;
            }

            watchesToRun = new List<WatchCriteria> { watch };
        }
        else
        {
            watchesToRun = store.Watches;
        }

        foreach (var watch in watchesToRun)
        {
            console.WriteLine($"Running watch: {watch.Name}");
            console.WriteLine(new string('-', 40));

            var criteria = ConvertToCriteria(watch);
            var results = await searchService.SearchAsync(criteria);

            // Filter results newer than LastCheckedDate
            var newResults = watch.LastCheckedDate.HasValue
                ? results.Where(r => r.PostedDate > watch.LastCheckedDate.Value).ToList()
                : results.ToList();

            if (newResults.Count == 0)
            {
                console.WriteLine("  No new postings found.");
            }
            else
            {
                console.WriteLine($"  Found {newResults.Count} new posting(s):");
                foreach (var posting in newResults)
                {
                    console.WriteLine($"    - {posting.Title} at {posting.Company}");
                    console.WriteLine($"      Location: {posting.Location} | Posted: {posting.PostedDate:yyyy-MM-dd}");
                    if (!string.IsNullOrEmpty(posting.Url))
                        console.WriteLine($"      URL: {posting.Url}");
                }
            }

            // Update LastCheckedDate
            watch.LastCheckedDate = DateTime.UtcNow;
            console.WriteLine("");
        }

        storage.Save(StorageFileName, store);
        return 0;
    }

    public static SearchCriteria ConvertToCriteria(WatchCriteria watch)
    {
        return new SearchCriteria
        {
            Keywords = watch.Keywords.ToArray(),
            Location = string.IsNullOrEmpty(watch.Location) ? "Toronto" : watch.Location,
            Type = string.IsNullOrEmpty(watch.JobType) ? "both" : watch.JobType,
            Remote = string.IsNullOrEmpty(watch.RemoteType) ? "any" : watch.RemoteType,
            MinRate = watch.MinRate,
            Sources = watch.Sources.ToArray()
        };
    }
}
