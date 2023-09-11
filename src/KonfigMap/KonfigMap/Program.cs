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

        //var rootCommand = new RootCommand("ASP.NET Core json configuration file to ConfigMap generator.");
        //rootCommand.SetHandler((context) =>
        //{

        //    Console.WriteLine($"Welcome to KonfigMap: the tool to generate ConfigMap files out of ASP.NET Core JSON settings/configuration files.");
        //    Console.WriteLine($"Run the following command to know the parameters:");
        //    Console.WriteLine($"KonfigMap --help");

        //});


        //var generateCommand = new Command("generate", "Generates ConfigMap out of ASP.NET Core json config files.");
        //generateCommand.IsHidden = true;

        //var inputOption = new Option<string>(new[] { "--input", "-i" }, "Path to folder which contains all of the json files.")
        //{
        //    IsRequired = true
        //};
        //var delimiterOption = new Option<string>(new[] { "--delimiter", "-d" }, getDefaultValue: () => "__", "Environment variable delimiter.");
        //var outputOption = new Option<string>(new[] { "--output", "-o" }, "Path to folder to store the generated ConfigMap files.")
        //{
        //    IsRequired = true
        //};

        //var tokenizeOption = new Option<bool>(new[] { "--tokenize", "-t" }, getDefaultValue: () => false, "Generate a tokenized ConfigMap files");
        //var tokenPrefixOption = new Option<string>(new[] { "--token-prefix", "-tp" }, getDefaultValue: () => "#{", "Token Prefix");
        //var tokenSuffixOption = new Option<string>(new[] { "--token-suffix", "-ts" }, getDefaultValue: () => "}#", "Token Suffix");

        //var configFilesOption = new Option<string[]>(new[] { "--config-file", "-cf" }, "Config Files");

        //generateCommand.AddOption(inputOption);
        //generateCommand.AddOption(outputOption);
        //generateCommand.AddOption(delimiterOption);
        //generateCommand.AddOption(tokenizeOption);
        //generateCommand.AddOption(tokenPrefixOption);
        //generateCommand.AddOption(tokenSuffixOption);
        //generateCommand.AddOption(configFilesOption);
        //generateCommand.SetHandler((input, output, delimiter, tokenize, tokenPrefix, tokenSuffix, configFiles) =>
        //{
        //    foreach (var configFile in configFiles)
        //    {
        //        Console.WriteLine(configFile);
        //    }
        //    var generateOptions = new GenerateOptions
        //    {
        //        InputPath = input,
        //        OutputPath = output,
        //        Delimiter = delimiter,
        //        Tokenize = tokenize,
        //        TokenPrefix = tokenPrefix,
        //        TokenSuffix = tokenSuffix
        //    };

        //    var service = new ConfigMapGeneratorService(generateOptions);

        //    service.Start();


        //}, inputOption, outputOption, delimiterOption, tokenizeOption, tokenPrefixOption, tokenSuffixOption, configFilesOption);

        //var propertiesGeneratorService = new PropertiesGeneratorService();
        //rootCommand.AddCommand(generateCommand);
        //rootCommand.AddCommand(propertiesGeneratorService.Command);
        //return await rootCommand.InvokeAsync(args);

    }
}