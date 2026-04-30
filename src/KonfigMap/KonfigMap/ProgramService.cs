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
        var rootCommand = new RootCommand("KonfigMap - Generate Kubernetes ConfigMap-compatible properties files from ASP.NET Core JSON configuration.");
        rootCommand.SetAction(_ =>
        {
            Console.WriteLine("KonfigMap: Generate Kubernetes ConfigMap-compatible properties files from ASP.NET Core JSON configuration.");
            Console.WriteLine();
            Console.WriteLine("Run 'KonfigMap --help' to see available commands and options.");
        });

        var appCommands = serviceProvider.GetServices<IAppCommand>();

        foreach (var appCommand in appCommands)
        {
            rootCommand.Subcommands.Add(appCommand.Command);
        }

        return await rootCommand.Parse(args).InvokeAsync();
    }
}
