using KonfigMap.Extensions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.CommandLine;
using System.Text;

namespace KonfigMap.Commands
{
    internal class PropertiesGeneratorCommand : IAppCommand
    {
        private readonly ILogger<PropertiesGeneratorCommand> _logger;

        public Command Command { get; set; }

        public PropertiesGeneratorCommand(ILogger<PropertiesGeneratorCommand> logger)
        {
            _logger = logger;

            var command = new Command("propsgen", "Generates properties files out of ASP.NET Core JSON config files.");

            var configFilesOption = new Option<FileInfo[]>(new[] { "--config-file", "-cf" }, "Collection of ASP.NET Core JOSN configuration files.")
            {
                IsRequired = false
            };

            var configDirsOption = new Option<DirectoryInfo[]>(new[] { "--config-dir", "-cd" }, "Collection of directories which contains ASP.NET Core JSON configuration Files.")
            {
                IsRequired = true,
            };

            var outputDirOption = new Option<DirectoryInfo>(new[] { "--output-dir", "-od" }, "Output directory for the generated properties files.")
            {
                IsRequired = true,
            };

            var outputFileNameOption = new Option<string>(new[] { "--output-filename", "-of" }, getDefaultValue: () => "env.properties", "Generate properties file name.");

            var delimiterOption = new Option<string>(new[] { "--delimiter", "-d" }, getDefaultValue: () => "__", "The environment variable delimiter of ':', ASP.NET Core default is '__'.");

            var prefixOption = new Option<string>(new[] { "--prefix", "-p" }, getDefaultValue: () => string.Empty, "The environment variable name prefix. ASP.NET Core parses configuration keys using either 'DOTNET_', 'ASPNETCORE_' or without any prefix.");

            command.AddOption(configFilesOption);
            command.AddOption(configDirsOption);
            command.AddOption(outputDirOption);
            command.AddOption(prefixOption);
            command.AddOption(outputFileNameOption);
            command.AddOption(delimiterOption);
            command.SetHandler((configFiles, configDirs, outputDir, prefix, filename, delimiter) =>
            {
                var configurationBuilder = new ConfigurationBuilder();

                foreach (FileInfo file in configFiles)
                {
                    if (file.Exists)
                    {
                        _logger.LogInformation("⚙️ Adding {file} config file.", file.FullName);
                        configurationBuilder.AddJsonFile(file.FullName, false, true);
                    }
                    else
                    {
                        _logger.LogWarning("⚠️ File {file} not found.", file.FullName);
                    }
                }

                foreach (DirectoryInfo dir in configDirs)
                {
                    if (dir.Exists)
                    {

                        _logger.LogInformation("> Adding json files in dir: {dir}", dir.FullName);
                        var jsonFiles = dir.GetFiles("*.json", SearchOption.AllDirectories);
                        foreach (FileInfo jsonFile in jsonFiles)
                        {
                            _logger.LogInformation(">> Adding {file} config file.", jsonFile.FullName);
                            configurationBuilder.AddJsonFile(jsonFile.FullName, false, true);
                        }

                    }
                    else
                    {
                        _logger.LogWarning("⚠️ Directory {dir} not found.", dir.FullName);
                    }
                }

                var configuration = configurationBuilder.Build();

                var configs = configuration.GetChildren();
                var data = GetChildConfigs(configs, delimiter, prefix);

                foreach (var config in data)
                {
                    _logger.LogInformation("{Key}={Value}", config.Key, config.Value);
                }


                var propsFilePath = Path.Combine(outputDir.FullName, filename);
                var contents = new StringBuilder();

                foreach (var config in data)
                {
                    contents.AppendLine($"{config.Key}={config.Value}");
                }

                File.WriteAllText(propsFilePath, contents.ToString(), Encoding.UTF8);
                _logger.LogInformation("Properties files generated at {file}", propsFilePath);


            }, configFilesOption, configDirsOption, outputDirOption, prefixOption, outputFileNameOption, delimiterOption);



            Command = command;

        }

        private Dictionary<string, string> GetChildConfigs(IEnumerable<IConfigurationSection> configurationSections, string delimiter, string prefix)
        {
            var data = new Dictionary<string, string>();

            foreach (var configurationSection in configurationSections)
            {
                var normalizedKey = $"{prefix}{configurationSection.Path.Replace(":", delimiter)}";
                data.Add(normalizedKey, configurationSection.Value);

                data.AddRange(GetChildConfigs(configurationSection.GetChildren(), delimiter, prefix));
            }


            return data;
        }
    }
}
