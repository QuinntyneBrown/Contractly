using System.CommandLine;
using System.CommandLine.IO;
using Contractly.Commands;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Contractly.Tests.Infrastructure;

/// <summary>
/// L2-1.3: Acceptance tests for Root Command and Command Registration.
/// Verifies root command has all required subcommands and --help works.
/// </summary>
public class RootCommandTests
{
    private readonly IServiceProvider _serviceProvider;

    public RootCommandTests()
    {
        _serviceProvider = Startup.ConfigureServices();
    }

    [Fact]
    public void RootCommand_HasCorrectDescription()
    {
        var rootCommand = CommandRegistration.CreateRootCommand(_serviceProvider);

        Assert.Contains("Contractly", rootCommand.Description);
    }

    [Fact]
    public void RootCommand_HasSearchSubcommand()
    {
        var rootCommand = CommandRegistration.CreateRootCommand(_serviceProvider);

        var subcommand = rootCommand.Subcommands.FirstOrDefault(c => c.Name == "search");
        Assert.NotNull(subcommand);
    }

    [Fact]
    public void RootCommand_HasMatchSubcommand()
    {
        var rootCommand = CommandRegistration.CreateRootCommand(_serviceProvider);

        var subcommand = rootCommand.Subcommands.FirstOrDefault(c => c.Name == "match");
        Assert.NotNull(subcommand);
    }

    [Fact]
    public void RootCommand_HasProfileSubcommand()
    {
        var rootCommand = CommandRegistration.CreateRootCommand(_serviceProvider);

        var subcommand = rootCommand.Subcommands.FirstOrDefault(c => c.Name == "profile");
        Assert.NotNull(subcommand);
    }

    [Fact]
    public void RootCommand_HasWatchSubcommand()
    {
        var rootCommand = CommandRegistration.CreateRootCommand(_serviceProvider);

        var subcommand = rootCommand.Subcommands.FirstOrDefault(c => c.Name == "watch");
        Assert.NotNull(subcommand);
    }

    [Fact]
    public void RootCommand_HasApplySubcommand()
    {
        var rootCommand = CommandRegistration.CreateRootCommand(_serviceProvider);

        var subcommand = rootCommand.Subcommands.FirstOrDefault(c => c.Name == "apply");
        Assert.NotNull(subcommand);
    }

    [Fact]
    public void RootCommand_HasExactlyFiveSubcommands()
    {
        var rootCommand = CommandRegistration.CreateRootCommand(_serviceProvider);

        Assert.Equal(5, rootCommand.Subcommands.Count);
    }

    [Fact]
    public async Task RootCommand_Help_DisplaysAllCommands()
    {
        var rootCommand = CommandRegistration.CreateRootCommand(_serviceProvider);

        var output = new StringWriter();
        var console = new TestConsoleForHelp(output);

        var result = await rootCommand.InvokeAsync("--help", console);

        var helpText = output.ToString();

        Assert.Equal(0, result);
        Assert.Contains("search", helpText);
        Assert.Contains("match", helpText);
        Assert.Contains("profile", helpText);
        Assert.Contains("watch", helpText);
        Assert.Contains("apply", helpText);
    }

    /// <summary>
    /// Simple IConsole implementation that captures output for help text assertions.
    /// </summary>
    private class TestConsoleForHelp : IConsole
    {
        private readonly StreamWriterWrapper _out;
        private readonly StreamWriterWrapper _error;

        public TestConsoleForHelp(StringWriter writer)
        {
            _out = new StreamWriterWrapper(writer);
            _error = new StreamWriterWrapper(new StringWriter());
        }

        public IStandardStreamWriter Out => _out;
        public IStandardStreamWriter Error => _error;
        public bool IsOutputRedirected => true;
        public bool IsErrorRedirected => true;
        public bool IsInputRedirected => true;

        private class StreamWriterWrapper : IStandardStreamWriter
        {
            private readonly StringWriter _writer;
            public StreamWriterWrapper(StringWriter writer) => _writer = writer;
            public void Write(string? value) => _writer.Write(value);
        }
    }
}
