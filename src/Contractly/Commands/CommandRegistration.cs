using System.CommandLine;
using Microsoft.Extensions.DependencyInjection;
using Contractly.Commands.Apply;
using Contractly.Commands.Profile;
using Contractly.Services;

namespace Contractly.Commands;

/// <summary>
/// Registers the root command and all subcommands for the Contractly CLI.
/// </summary>
public static class CommandRegistration
{
    public static RootCommand CreateRootCommand(IServiceProvider serviceProvider)
    {
        var rootCommand = new RootCommand("Contractly - Smart contract clause management CLI");

        var storage = serviceProvider.GetRequiredService<IStorageService>();

        rootCommand.AddCommand(CreateSearchCommand());
        rootCommand.AddCommand(CreateMatchCommand());
        rootCommand.AddCommand(ProfileCommandGroup.Create(storage));
        rootCommand.AddCommand(CreateWatchCommand());
        rootCommand.AddCommand(ApplyCommandGroup.Create(storage));

        return rootCommand;
    }

    private static Command CreateSearchCommand()
    {
        var command = new Command("search", "Search for contract clauses");
        command.SetHandler(() =>
        {
            Console.WriteLine("Search command executed.");
        });
        return command;
    }

    private static Command CreateMatchCommand()
    {
        var command = new Command("match", "Match contract clauses against templates");
        command.SetHandler(() =>
        {
            Console.WriteLine("Match command executed.");
        });
        return command;
    }

    private static Command CreateWatchCommand()
    {
        var command = new Command("watch", "Watch for contract changes");
        command.SetHandler(() =>
        {
            Console.WriteLine("Watch command executed.");
        });
        return command;
    }
}
