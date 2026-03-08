using System.CommandLine;

namespace Contractly.Commands;

/// <summary>
/// Registers the root command and all subcommands for the Contractly CLI.
/// </summary>
public static class CommandRegistration
{
    public static RootCommand CreateRootCommand(IServiceProvider serviceProvider)
    {
        var rootCommand = new RootCommand("Contractly - Smart contract clause management CLI");

        rootCommand.AddCommand(CreateSearchCommand());
        rootCommand.AddCommand(CreateMatchCommand());
        rootCommand.AddCommand(CreateProfileCommand());
        rootCommand.AddCommand(CreateWatchCommand());
        rootCommand.AddCommand(CreateApplyCommand());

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

    private static Command CreateProfileCommand()
    {
        var command = new Command("profile", "Manage user profiles and preferences");
        command.SetHandler(() =>
        {
            Console.WriteLine("Profile command executed.");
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

    private static Command CreateApplyCommand()
    {
        var command = new Command("apply", "Apply contract clause modifications");
        command.SetHandler(() =>
        {
            Console.WriteLine("Apply command executed.");
        });
        return command;
    }
}
