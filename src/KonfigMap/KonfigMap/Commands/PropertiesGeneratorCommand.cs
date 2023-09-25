using KonfigMap.Extensions;
using KonfigMap.Options;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.CommandLine;
using System.Text;
using System.Text.RegularExpressions;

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

            var configFilesOption = new Option<FileInfo[]>(new[] { "--config-file", "-cf" }, "Collection of ASP.NET Core JOSN configuration files (file paths).")
            {
                IsRequired = false
            };

            var configDirsOption = new Option<DirectoryInfo[]>(new[] { "--config-dir", "-cd" }, "Collection of directories which contains ASP.NET Core JSON configuration Files.")
            {
                IsRequired = true,
            };

            var outputDirOption = new Option<DirectoryInfo>(new[] { "--output-dir", "-od" }, getDefaultValue: () => new DirectoryInfo(PropsGenDefaults.OutputDirectory), "Output directory for the generated properties files.");


            var outputFileNameOption = new Option<string>(new[] { "--output-filename", "-of" }, getDefaultValue: () => PropsGenDefaults.OutputFilename, "Generate properties file name.");

            var envVarDelimiterOption = new Option<string>(new[] { "--env-delimiter", "-ed" }, getDefaultValue: () => PropsGenDefaults.EnvironmentVariableDelimiter, "The environment variable delimiter of ':', ASP.NET Core default is '__'.");

            var envVarPrefixOption = new Option<string>(new[] { "--env-prefix", "-ep" }, getDefaultValue: () => PropsGenDefaults.EnvironmentVariablePrefix, "The environment variable name prefix. ASP.NET Core parses configuration keys using either 'DOTNET_', 'ASPNETCORE_' or without any prefix.");

            var keyExclusionRegexOption = new Option<string>(new[] { "--key-exclusion-regex", "-ker" }, getDefaultValue: () => PropsGenDefaults.KeyExclusionRegex, "Key Exclusion Regex Patten to exclude matched key from being generated in .properties file.");

            var tokenizeOption = new Option<bool>(new[] { "--tokenize", "-t" }, getDefaultValue: () => PropsGenDefaults.ShouldTokenize, "Should generates the properties values as tokens?");

            var tokenizePrefixOption = new Option<string>(new[] { "--tokenize-prefix", "-tp" }, getDefaultValue: () => PropsGenDefaults.TokenPrefix, "Token prefix.");

            var tokenizeSuffixOption = new Option<string>(new[] { "--tokenize-suffix", "-ts" }, getDefaultValue: () => PropsGenDefaults.TokenSuffix, "Token suffix.");


            command.AddOption(configDirsOption);
            command.AddOption(configFilesOption);
            command.AddOption(outputDirOption);
            command.AddOption(outputFileNameOption);
            command.AddOption(envVarPrefixOption);
            command.AddOption(envVarDelimiterOption);
            command.AddOption(keyExclusionRegexOption);
            command.AddOption(tokenizeOption);
            command.AddOption(tokenizePrefixOption);
            command.AddOption(tokenizeSuffixOption);
            command.SetHandler(context =>
            {
                var configFiles = context.ParseResult.GetValueForOption(configFilesOption);
                var configDirs = context.ParseResult.GetValueForOption(configDirsOption);
                var outputDir = context.ParseResult.GetValueForOption(outputDirOption);
                var outputFile = context.ParseResult.GetValueForOption(outputFileNameOption);
                var envVarPrefix = context.ParseResult.GetValueForOption(envVarPrefixOption);
                var envVarDelimiter = context.ParseResult.GetValueForOption(envVarDelimiterOption);
                var shouldTokenize = context.ParseResult.GetValueForOption(tokenizeOption);
                var tokenizePrefix = context.ParseResult.GetValueForOption(tokenizePrefixOption);
                var tokenizeSuffix = context.ParseResult.GetValueForOption(tokenizeSuffixOption);
                var keyExclusionRegex = context.ParseResult.GetValueForOption(keyExclusionRegexOption);

                var propsgenOptions = new PropsGenOptions
                {
                    ConfigFiles = new List<FileInfo>(configFiles),
                    ConfigDirectories = new List<DirectoryInfo>(configDirs),
                    OutputDirectory = outputDir,
                    OutputFilename = outputFile,
                    EnvironmentVariableDelimiter = envVarDelimiter,
                    EnvironmentVariablePrefix = envVarPrefix,
                    ShouldTokenize = shouldTokenize,
                    TokenPrefix = tokenizePrefix,
                    TokenSuffix = tokenizeSuffix,
                    KeyExclusionRegex = keyExclusionRegex
                };

                Generate(propsgenOptions);
            });

            Command = command;

        }

        private void Generate(PropsGenOptions propsGenOptions)
        {
            var configurationBuilder = new ConfigurationBuilder();

            foreach (FileInfo file in propsGenOptions.ConfigFiles)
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

            foreach (DirectoryInfo dir in propsGenOptions.ConfigDirectories)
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
            var data = GetChildConfigs(configs, propsGenOptions);

            foreach (var config in data)
            {
                _logger.LogInformation("{Key}={Value}", config.Key, config.Value);
            }


            var propsFilePath = Path.Combine(propsGenOptions.OutputDirectory.FullName, propsGenOptions.OutputFilename);
            var contents = new StringBuilder();

            foreach (var config in data)
            {
                contents.AppendLine($"{config.Key}={config.Value}");
            }

            File.WriteAllText(propsFilePath, contents.ToString(), Encoding.UTF8);
            _logger.LogInformation("Properties files generated at {file}", propsFilePath);
        }

        private Dictionary<string, string> GetChildConfigs(IEnumerable<IConfigurationSection> configurationSections, PropsGenOptions propsGenOptions)
        {
            var data = new Dictionary<string, string>();

            foreach (var configurationSection in configurationSections)
            {
                var normalizedKey = $"{propsGenOptions.EnvironmentVariablePrefix}{configurationSection.Path.Replace(":", propsGenOptions.EnvironmentVariableDelimiter)}";
                var value = configurationSection.Value;
                if (propsGenOptions.ShouldTokenize)
                {
                    value = $"{propsGenOptions.TokenPrefix}{normalizedKey}{propsGenOptions.TokenSuffix}";
                }

                if (!string.IsNullOrWhiteSpace(propsGenOptions.KeyExclusionRegex) &&
                    Regex.IsMatch(normalizedKey, propsGenOptions.KeyExclusionRegex, RegexOptions.None, TimeSpan.FromMilliseconds(500)))
                {
                    _logger.LogWarning("Key {key} is excluded because it matched {regex}", normalizedKey, propsGenOptions.KeyExclusionRegex);
                }
                else
                {
                    data.Add(normalizedKey, value);
                }

                data.AddRange(GetChildConfigs(configurationSection.GetChildren(), propsGenOptions));
            }


            return data;
        }
    }
}
