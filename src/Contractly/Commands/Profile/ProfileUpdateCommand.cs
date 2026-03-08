using System.CommandLine;
using System.CommandLine.Invocation;
using Contractly.Services;

namespace Contractly.Commands.Profile;

/// <summary>
/// Handles the "contractly profile update" command.
/// Updates individual profile fields via command-line options.
/// </summary>
public class ProfileUpdateCommand
{
    public static readonly Option<string?> NameOption = new("--name", "Your full name");
    public static readonly Option<string?> EmailOption = new("--email", "Your email address");
    public static readonly Option<string?> LocationOption = new("--location", "Your location");
    public static readonly Option<string?> TitleOption = new("--title", "Your professional title");
    public static readonly Option<decimal?> RateOption = new("--rate", "Your desired rate");
    public static readonly Option<string?> JobTypeOption = new("--job-type", "Preferred job type (contract/permanent/both)");
    public static readonly Option<string?> RemoteOption = new("--remote", "Remote preference (remote/hybrid/onsite/any)");
    public static readonly Option<string?> AddSkillOption = new("--add-skill", "Add a skill to your profile");
    public static readonly Option<string?> RemoveSkillOption = new("--remove-skill", "Remove a skill from your profile");
    public static readonly Option<string?> AddLocationOption = new("--add-location", "Add a preferred location");
    public static readonly Option<string?> RemoveLocationOption = new("--remove-location", "Remove a preferred location");

    public static Command Create()
    {
        var command = new Command("update", "Update your profile")
        {
            NameOption,
            EmailOption,
            LocationOption,
            TitleOption,
            RateOption,
            JobTypeOption,
            RemoteOption,
            AddSkillOption,
            RemoveSkillOption,
            AddLocationOption,
            RemoveLocationOption
        };

        return command;
    }

    public static int Execute(
        IStorageService storage,
        IConsole console,
        string? name = null,
        string? email = null,
        string? location = null,
        string? title = null,
        decimal? rate = null,
        string? jobType = null,
        string? remote = null,
        string? addSkill = null,
        string? removeSkill = null,
        string? addLocation = null,
        string? removeLocation = null)
    {
        var profile = storage.Load<Models.Profile>("profile.json") ?? new Models.Profile();

        bool updated = false;

        if (name is not null)
        {
            profile.Name = name;
            updated = true;
        }

        if (email is not null)
        {
            profile.Email = email;
            updated = true;
        }

        if (location is not null)
        {
            profile.Location = location;
            updated = true;
        }

        if (title is not null)
        {
            profile.Title = title;
            updated = true;
        }

        if (rate.HasValue)
        {
            profile.DesiredRate = rate.Value;
            updated = true;
        }

        if (jobType is not null)
        {
            var validJobTypes = new[] { "contract", "permanent", "both" };
            if (!validJobTypes.Contains(jobType.ToLowerInvariant()))
            {
                console.WriteLine($"Invalid job type '{jobType}'. Must be one of: contract, permanent, both.");
                return 1;
            }
            profile.PreferredJobType = jobType.ToLowerInvariant();
            updated = true;
        }

        if (remote is not null)
        {
            var validRemoteOptions = new[] { "remote", "hybrid", "onsite", "any" };
            if (!validRemoteOptions.Contains(remote.ToLowerInvariant()))
            {
                console.WriteLine($"Invalid remote preference '{remote}'. Must be one of: remote, hybrid, onsite, any.");
                return 1;
            }
            profile.PreferredRemote = remote.ToLowerInvariant();
            updated = true;
        }

        if (addSkill is not null)
        {
            if (!profile.Skills.Contains(addSkill, StringComparer.OrdinalIgnoreCase))
            {
                profile.Skills.Add(addSkill);
                updated = true;
            }
            else
            {
                console.WriteLine($"Skill '{addSkill}' already exists in your profile.");
            }
        }

        if (removeSkill is not null)
        {
            var existing = profile.Skills.FirstOrDefault(s =>
                string.Equals(s, removeSkill, StringComparison.OrdinalIgnoreCase));
            if (existing is not null)
            {
                profile.Skills.Remove(existing);
                updated = true;
            }
            else
            {
                console.WriteLine($"Skill '{removeSkill}' not found in your profile.");
            }
        }

        if (addLocation is not null)
        {
            if (!profile.PreferredLocations.Contains(addLocation, StringComparer.OrdinalIgnoreCase))
            {
                profile.PreferredLocations.Add(addLocation);
                updated = true;
            }
            else
            {
                console.WriteLine($"Location '{addLocation}' already exists in your preferred locations.");
            }
        }

        if (removeLocation is not null)
        {
            var existing = profile.PreferredLocations.FirstOrDefault(l =>
                string.Equals(l, removeLocation, StringComparison.OrdinalIgnoreCase));
            if (existing is not null)
            {
                profile.PreferredLocations.Remove(existing);
                updated = true;
            }
            else
            {
                console.WriteLine($"Location '{removeLocation}' not found in your preferred locations.");
            }
        }

        if (updated)
        {
            storage.Save("profile.json", profile);
            console.WriteLine("Profile updated successfully.");
        }
        else
        {
            console.WriteLine("No changes specified. Use --help to see available options.");
        }

        return 0;
    }
}
