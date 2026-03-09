using System.CommandLine;
using System.CommandLine.IO;
using Contractly.Models;
using Contractly.Services;

namespace Contractly.Commands.Search;

/// <summary>
/// Builds the "search" command with all options and handler logic.
/// </summary>
public static class SearchCommand
{
    public static readonly Option<string[]> KeywordsOption =
        new("--keywords", "Keywords to search for (defaults to profile skills)")
        { AllowMultipleArgumentsPerToken = true };

    public static readonly Option<string> LocationOption =
        new("--location", () => "Toronto", "Location to search in");

    public static readonly Option<string> TypeOption =
        new("--type", () => "both", "Job type: contract, permanent, or both");

    public static readonly Option<string> RemoteOption =
        new("--remote", () => "any", "Remote preference: remote, hybrid, onsite, or any");

    public static readonly Option<decimal?> MinRateOption =
        new("--min-rate", "Minimum hourly rate");

    public static readonly Option<string[]> SourceOption =
        new("--source", "Job sources to search (defaults to all)")
        { AllowMultipleArgumentsPerToken = true };

    /// <summary>
    /// Creates the System.CommandLine Command definition with all options.
    /// </summary>
    public static Command Create()
    {
        var command = new Command("search", "Search for job postings");

        command.AddOption(KeywordsOption);
        command.AddOption(LocationOption);
        command.AddOption(TypeOption);
        command.AddOption(RemoteOption);
        command.AddOption(MinRateOption);
        command.AddOption(SourceOption);

        return command;
    }

    /// <summary>
    /// Executes the search command logic. Returns an exit code.
    /// </summary>
    public static async Task<int> ExecuteAsync(
        IJobSearchService searchService,
        IStorageService storage,
        IConsole console,
        string[]? keywords,
        string location,
        string type,
        string remote,
        decimal? minRate,
        string[]? sources)
    {
        // Validate --type
        var validTypes = new[] { "contract", "permanent", "both" };
        if (!validTypes.Contains(type, StringComparer.OrdinalIgnoreCase))
        {
            console.Error.Write($"Invalid --type value: '{type}'. Must be one of: contract, permanent, both.\n");
            return 1;
        }

        // Validate --remote
        var validRemotes = new[] { "remote", "hybrid", "onsite", "any" };
        if (!validRemotes.Contains(remote, StringComparer.OrdinalIgnoreCase))
        {
            console.Error.Write($"Invalid --remote value: '{remote}'. Must be one of: remote, hybrid, onsite, any.\n");
            return 1;
        }

        // Resolve defaults from profile
        var profile = storage.Load<Models.Profile>("profile.json");

        var resolvedKeywords = keywords != null && keywords.Length > 0
            ? keywords
            : profile?.Skills.ToArray() ?? Array.Empty<string>();

        var resolvedLocation = location != "Toronto" || profile?.Location == null
            ? location
            : profile.Location;

        var criteria = new SearchCriteria
        {
            Keywords = resolvedKeywords,
            Location = resolvedLocation,
            Type = type,
            Remote = remote,
            MinRate = minRate,
            Sources = sources ?? Array.Empty<string>()
        };

        var results = await searchService.SearchAsync(criteria);

        if (results.Count == 0)
        {
            console.Out.Write("No job postings found matching your criteria.\n");
            return 0;
        }

        // Sort by date descending
        var sorted = results.OrderByDescending(j => j.PostedDate).ToList();

        DisplayResults(console, sorted);

        return 0;
    }

    /// <summary>
    /// Displays search results in a formatted console table.
    /// </summary>
    public static void DisplayResults(IConsole console, IReadOnlyList<JobPosting> results)
    {
        // Column headers and widths
        const int titleWidth = 30;
        const int companyWidth = 20;
        const int locationWidth = 18;
        const int typeWidth = 12;
        const int remoteWidth = 10;
        const int rateWidth = 10;
        const int sourceWidth = 12;

        var header = string.Format(
            "{0}  {1}  {2}  {3}  {4}  {5}  {6}",
            "Title".PadRight(titleWidth),
            "Company".PadRight(companyWidth),
            "Location".PadRight(locationWidth),
            "Type".PadRight(typeWidth),
            "Remote".PadRight(remoteWidth),
            "Rate".PadRight(rateWidth),
            "Source".PadRight(sourceWidth));

        var separator = new string('-', header.Length);

        console.Out.Write(header + "\n");
        console.Out.Write(separator + "\n");

        foreach (var job in results)
        {
            var rateDisplay = job.Rate.HasValue ? $"${job.Rate:F0}/hr" : "N/A";

            var line = string.Format(
                "{0}  {1}  {2}  {3}  {4}  {5}  {6}",
                Truncate(job.Title, titleWidth).PadRight(titleWidth),
                Truncate(job.Company, companyWidth).PadRight(companyWidth),
                Truncate(job.Location, locationWidth).PadRight(locationWidth),
                Truncate(job.JobType, typeWidth).PadRight(typeWidth),
                Truncate(job.RemoteType, remoteWidth).PadRight(remoteWidth),
                rateDisplay.PadRight(rateWidth),
                Truncate(job.Source, sourceWidth).PadRight(sourceWidth));

            console.Out.Write(line + "\n");
        }

        console.Out.Write($"\n{results.Count} result(s) found.\n");
    }

    private static string Truncate(string value, int maxLength)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;
        return value.Length <= maxLength ? value : value[..(maxLength - 3)] + "...";
    }
}
