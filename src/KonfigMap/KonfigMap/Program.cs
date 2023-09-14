using KonfigMap.Commands;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;
using Serilog.Events;
using System.Reflection;

namespace KonfigMap;
internal class Program
{
    private static async Task<int> Main(string[] args)
    {
        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Debug()
            .MinimumLevel.Override("Microsoft", LogEventLevel.Information)
            .MinimumLevel.Override("Microsoft.Hosting.Lifetime", LogEventLevel.Warning)
            .Enrich.FromLogContext()
            .WriteTo.Console()
            .CreateLogger();

        var host = Host
            .CreateDefaultBuilder(args)
            .ConfigureServices(services =>
            {
                var appCommands = Assembly
                .GetExecutingAssembly()
                .GetTypes()
                .Where(t => typeof(IAppCommand).IsAssignableFrom(t) && !t.IsAbstract && !t.IsInterface);

                foreach (var appCommand in appCommands)
                {
                    services.AddTransient(typeof(IAppCommand), appCommand);

                }

                services.AddSingleton<ProgramService>();
            })
            .UseSerilog()
            .Build();

        var programService = host.Services.GetRequiredService<ProgramService>();
        return await programService.RunAsync(args);
    }
}