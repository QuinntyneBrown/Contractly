using System.CommandLine;
using Contractly;
using Contractly.Commands;

var serviceProvider = Startup.ConfigureServices();
var rootCommand = CommandRegistration.CreateRootCommand(serviceProvider);

return await rootCommand.InvokeAsync(args);
