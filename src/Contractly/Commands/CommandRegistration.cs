using System.CommandLine;
using System.CommandLine.Invocation;
using Microsoft.Extensions.DependencyInjection;
using Contractly.Commands.Apply;
using Contractly.Commands.Match;
using Contractly.Commands.Profile;
using Contractly.Commands.Search;
using Contractly.Commands.Watch;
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
        var searchService = serviceProvider.GetRequiredService<IJobSearchService>();
        var matchingService = serviceProvider.GetRequiredService<IMatchingService>();
        var httpClient = serviceProvider.GetRequiredService<HttpClient>();

        rootCommand.AddCommand(CreateSearchCommand(searchService, storage));
        rootCommand.AddCommand(MatchCommand.Create(storage, matchingService, httpClient));
        rootCommand.AddCommand(ProfileCommandGroup.Create(storage));
        rootCommand.AddCommand(WatchCommandGroup.Create(storage, searchService));
        rootCommand.AddCommand(ApplyCommandGroup.Create(storage));

        return rootCommand;
    }

    private static Command CreateSearchCommand(IJobSearchService searchService, IStorageService storage)
    {
        var command = SearchCommand.Create();
        command.SetHandler(async (InvocationContext context) =>
        {
            var console = context.Console;
            var result = context.ParseResult;

            context.ExitCode = await SearchCommand.ExecuteAsync(
                searchService,
                storage,
                console,
                keywords: result.GetValueForOption(SearchCommand.KeywordsOption),
                location: result.GetValueForOption(SearchCommand.LocationOption)!,
                type: result.GetValueForOption(SearchCommand.TypeOption)!,
                remote: result.GetValueForOption(SearchCommand.RemoteOption)!,
                minRate: result.GetValueForOption(SearchCommand.MinRateOption),
                sources: result.GetValueForOption(SearchCommand.SourceOption));
        });
        return command;
    }
}
