using KonfigMap.Commands;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;
using Serilog.Core;
using Serilog.Events;

namespace KonfigMap;
internal class Program
{
    internal static readonly LoggingLevelSwitch LevelSwitch = new(LogEventLevel.Information);

    private static async Task<int> Main(string[] args)
    {
        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.ControlledBy(LevelSwitch)
            .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
            .MinimumLevel.Override("Microsoft.Hosting.Lifetime", LogEventLevel.Warning)
            .Enrich.FromLogContext()
            .WriteTo.Console()
            .CreateLogger();

        var host = Host
            .CreateDefaultBuilder(args)
            .ConfigureServices(services =>
            {
                services.AddSingleton<PropertiesGeneratorCommand>();
                services.AddSingleton<ProgramService>();
            })
            .UseSerilog()
            .Build();

        var programService = host.Services.GetRequiredService<ProgramService>();
        return await programService.RunAsync(args);
    }
}