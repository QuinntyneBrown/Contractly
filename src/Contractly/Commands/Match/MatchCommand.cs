using System.CommandLine;
using System.CommandLine.Invocation;
using Contractly.Models;
using Contractly.Services;

namespace Contractly.Commands.Match;

/// <summary>
/// Implements the "match" command which scores a job description against the user's profile.
/// Accepts input via --file, --url, or stdin.
/// </summary>
public static class MatchCommand
{
    public static Command Create(IStorageService storage, IMatchingService matchingService, HttpClient httpClient)
    {
        var fileOption = new Option<string?>("--file", "Path to a file containing the job description");
        var urlOption = new Option<string?>("--url", "URL to fetch the job description from");

        var command = new Command("match", "Match a job description against your profile")
        {
            fileOption,
            urlOption
        };

        command.SetHandler(async (InvocationContext ctx) =>
        {
            var filePath = ctx.ParseResult.GetValueForOption(fileOption);
            var url = ctx.ParseResult.GetValueForOption(urlOption);

            var result = await ExecuteAsync(storage, matchingService, httpClient, ctx.Console, filePath, url);
            ctx.ExitCode = result;
        });

        return command;
    }

    public static async Task<int> ExecuteAsync(
        IStorageService storage,
        IMatchingService matchingService,
        HttpClient httpClient,
        IConsole console,
        string? filePath,
        string? url,
        TextReader? stdinReader = null)
    {
        // Load profile
        var profile = storage.Load<Models.Profile>("profile.json");
        if (profile is null)
        {
            console.WriteLine("No profile configured. Use 'contractly profile update' or 'contractly profile import' to create one.");
            return 1;
        }

        // Get job description from one of the three sources
        string? jobDescription = null;

        if (!string.IsNullOrWhiteSpace(filePath))
        {
            jobDescription = await ReadFromFileAsync(filePath, console);
        }
        else if (!string.IsNullOrWhiteSpace(url))
        {
            jobDescription = await ReadFromUrlAsync(url, httpClient, console);
        }
        else
        {
            // Try stdin
            var reader = stdinReader ?? Console.In;
            jobDescription = await ReadFromStdinAsync(reader, console);
        }

        if (string.IsNullOrWhiteSpace(jobDescription))
        {
            console.WriteLine("No job description provided. Use --file <path>, --url <url>, or pipe text via stdin.");
            return 1;
        }

        // Perform matching
        var result = matchingService.Match(profile, jobDescription);

        // Display results
        DisplayResult(result, console);

        return 0;
    }

    private static async Task<string?> ReadFromFileAsync(string filePath, IConsole console)
    {
        try
        {
            if (!File.Exists(filePath))
            {
                console.WriteLine($"File not found: {filePath}");
                return null;
            }
            return await File.ReadAllTextAsync(filePath);
        }
        catch (Exception ex)
        {
            console.WriteLine($"Error reading file: {ex.Message}");
            return null;
        }
    }

    private static async Task<string?> ReadFromUrlAsync(string url, HttpClient httpClient, IConsole console)
    {
        try
        {
            var response = await httpClient.GetAsync(url);
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadAsStringAsync();
        }
        catch (Exception ex)
        {
            console.WriteLine($"Error fetching URL: {ex.Message}");
            return null;
        }
    }

    private static async Task<string?> ReadFromStdinAsync(TextReader reader, IConsole console)
    {
        try
        {
            var text = await reader.ReadToEndAsync();
            return string.IsNullOrWhiteSpace(text) ? null : text;
        }
        catch (Exception ex)
        {
            console.WriteLine($"Error reading stdin: {ex.Message}");
            return null;
        }
    }

    public static void DisplayResult(MatchResult result, IConsole console)
    {
        console.WriteLine($"Overall Match: {result.OverallScore}% - {result.Recommendation}");
        console.WriteLine("");

        if (result.MatchedSkills.Count > 0)
        {
            console.WriteLine("Matched Skills:");
            foreach (var skill in result.MatchedSkills)
            {
                console.WriteLine($"  + {skill}");
            }
        }
        else
        {
            console.WriteLine("Matched Skills: (none)");
        }

        console.WriteLine("");

        if (result.MissingSkills.Count > 0)
        {
            console.WriteLine("Missing Skills:");
            foreach (var skill in result.MissingSkills)
            {
                console.WriteLine($"  - {skill}");
            }
        }
        else
        {
            console.WriteLine("Missing Skills: (none)");
        }

        console.WriteLine("");
        console.WriteLine($"Recommendation: {result.Recommendation}");
    }
}
