using System.CommandLine;
using System.CommandLine.Invocation;
using Contractly.Services;

namespace Contractly.Commands.Profile;

/// <summary>
/// Builds the "profile" command group with subcommands: show, update, import.
/// </summary>
public class ProfileCommandGroup
{
    public static Command Create(IStorageService storage)
    {
        var profileCommand = new Command("profile", "Manage your professional profile");

        // --- show subcommand ---
        var showCommand = ProfileShowCommand.Create();
        showCommand.SetHandler(async (InvocationContext context) =>
        {
            var console = context.Console;
            context.ExitCode = await ProfileShowCommand.ExecuteAsync(storage, console);
        });

        // --- update subcommand ---
        var updateCommand = ProfileUpdateCommand.Create();
        updateCommand.SetHandler(async (InvocationContext context) =>
        {
            var console = context.Console;
            var result = context.ParseResult;

            context.ExitCode = await ProfileUpdateCommand.ExecuteAsync(
                storage,
                console,
                name: result.GetValueForOption(ProfileUpdateCommand.NameOption),
                email: result.GetValueForOption(ProfileUpdateCommand.EmailOption),
                location: result.GetValueForOption(ProfileUpdateCommand.LocationOption),
                title: result.GetValueForOption(ProfileUpdateCommand.TitleOption),
                rate: result.GetValueForOption(ProfileUpdateCommand.RateOption),
                jobType: result.GetValueForOption(ProfileUpdateCommand.JobTypeOption),
                remote: result.GetValueForOption(ProfileUpdateCommand.RemoteOption),
                addSkill: result.GetValueForOption(ProfileUpdateCommand.AddSkillOption),
                removeSkill: result.GetValueForOption(ProfileUpdateCommand.RemoveSkillOption),
                addLocation: result.GetValueForOption(ProfileUpdateCommand.AddLocationOption),
                removeLocation: result.GetValueForOption(ProfileUpdateCommand.RemoveLocationOption));
        });

        // --- import subcommand ---
        var importCommand = ProfileImportCommand.Create();
        importCommand.SetHandler(async (InvocationContext context) =>
        {
            var console = context.Console;
            var filePath = context.ParseResult.GetValueForOption(ProfileImportCommand.FileOption)!;

            context.ExitCode = await ProfileImportCommand.ExecuteAsync(storage, console, filePath);
        });

        profileCommand.AddCommand(showCommand);
        profileCommand.AddCommand(updateCommand);
        profileCommand.AddCommand(importCommand);

        return profileCommand;
    }
}
