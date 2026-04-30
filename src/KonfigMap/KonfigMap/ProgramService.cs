using KonfigMap.Commands;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.CommandLine;

namespace KonfigMap;

internal class ProgramService(ILogger<ProgramService> logger, IServiceProvider serviceProvider)
{
    public async Task<int> RunAsync(string[] args)
    {
        logger.LogTrace("Starting with args: {args}", args);
        var rootCommand = new RootCommand("ASP.NET Core json configuration file to ConfigMap generator.");
        rootCommand.SetAction(_ =>
        {
            Console.WriteLine("Welcome to KonfigMap: the tool to generate ConfigMap files out of ASP.NET Core JSON settings/configuration files.");
            Console.WriteLine("Run the following command to know the parameters:");
            Console.WriteLine("KonfigMap --help");
        });

        var appCommands = serviceProvider.GetServices<IAppCommand>();

        foreach (var appCommand in appCommands)
        {
            rootCommand.Subcommands.Add(appCommand.Command);
        }

        return await rootCommand.Parse(args).InvokeAsync();
    }
}
