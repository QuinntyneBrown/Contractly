using System.CommandLine;
using System.CommandLine.Invocation;
using Contractly.Services;

namespace Contractly.Commands.Profile;

/// <summary>
/// Handles the "contractly profile show" command.
/// Displays the current profile or a message if none is configured.
/// </summary>
public class ProfileShowCommand
{
    public static Command Create()
    {
        var command = new Command("show", "Display your profile");
        return command;
    }

    public static int Execute(IStorageService storage, IConsole console)
    {
        var profile = storage.Load<Models.Profile>("profile.json");

        if (profile is null)
        {
            console.WriteLine("No profile configured. Use 'contractly profile update' or 'contractly profile import' to create one.");
            return 0;
        }

        PrintProfile(profile, console);
        return 0;
    }

    private static void PrintProfile(Models.Profile profile, IConsole console)
    {
        if (!string.IsNullOrWhiteSpace(profile.Name))
            console.WriteLine($"Name:        {profile.Name}");

        if (!string.IsNullOrWhiteSpace(profile.Email))
            console.WriteLine($"Email:       {profile.Email}");

        if (!string.IsNullOrWhiteSpace(profile.Phone))
            console.WriteLine($"Phone:       {profile.Phone}");

        if (!string.IsNullOrWhiteSpace(profile.Location))
            console.WriteLine($"Location:    {profile.Location}");

        if (!string.IsNullOrWhiteSpace(profile.Title))
            console.WriteLine($"Title:       {profile.Title}");

        if (!string.IsNullOrWhiteSpace(profile.Summary))
            console.WriteLine($"Summary:     {profile.Summary}");

        if (profile.Skills.Count > 0)
            console.WriteLine($"Skills:      {string.Join(", ", profile.Skills)}");

        if (profile.YearsOfExperience > 0)
            console.WriteLine($"Experience:  {profile.YearsOfExperience} years");

        if (profile.DesiredRate > 0)
            console.WriteLine($"Rate:        {profile.DesiredRate:C}");

        if (!string.IsNullOrWhiteSpace(profile.PreferredJobType))
            console.WriteLine($"Job Type:    {profile.PreferredJobType}");

        if (!string.IsNullOrWhiteSpace(profile.PreferredRemote))
            console.WriteLine($"Remote:      {profile.PreferredRemote}");

        if (profile.PreferredLocations.Count > 0)
            console.WriteLine($"Locations:   {string.Join(", ", profile.PreferredLocations)}");
    }
}

/// <summary>
/// Extension to write lines to IConsole, which only exposes Out/Error writers.
/// </summary>
public static class ConsoleExtensions
{
    public static void WriteLine(this IConsole console, string message)
    {
        console.Out.Write(message + Environment.NewLine);
    }
}
