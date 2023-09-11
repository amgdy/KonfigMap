using KonfigMap.Commands;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.CommandLine;

namespace KonfigMap
{
    internal class ProgramService
    {
        private readonly ILogger<ProgramService> _logger;
        private readonly IServiceProvider _serviceProvider;


        public ProgramService(ILogger<ProgramService> logger, IServiceProvider serviceProvider)
        {
            _logger = logger;
            _serviceProvider = serviceProvider;
        }

        public async Task<int> RunAsync(string[] args)
        {
            _logger.LogTrace("Starting with args: {args}", args);
            var rootCommand = new RootCommand("ASP.NET Core json configuration file to ConfigMap generator.");
            rootCommand.SetHandler((context) =>
            {

                Console.WriteLine($"Welcome to KonfigMap: the tool to generate ConfigMap files out of ASP.NET Core JSON settings/configuration files.");
                Console.WriteLine($"Run the following command to know the parameters:");
                Console.WriteLine($"KonfigMap --help");

            });

            var appCommands = _serviceProvider.GetServices<IAppCommand>();

            foreach (var appCommand in appCommands)
            {
                rootCommand.AddCommand(appCommand.Command);
            }

            return await rootCommand.InvokeAsync(args);
        }
    }
}
