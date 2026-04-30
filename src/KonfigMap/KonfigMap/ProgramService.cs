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

        // Get the generate command and use it as the root command for simplicity
        // Users can just run: konfigmap -f appsettings.json
        var generateCommand = serviceProvider.GetRequiredService<PropertiesGeneratorCommand>();
        var rootCommand = generateCommand.Command;

        return await rootCommand.Parse(args).InvokeAsync();
    }
}
