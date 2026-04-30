using KonfigMap.Extensions;
using KonfigMap.Options;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.CommandLine;
using System.CommandLine.Parsing;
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

            var configFilesOption = new Option<FileInfo[]>("--config-file");
            configFilesOption.Description = "Collection of ASP.NET Core JSON configuration files (file paths).";
            configFilesOption.Aliases.Add("-cf");

            var configDirsOption = new Option<DirectoryInfo[]>("--config-dir");
            configDirsOption.Description = "Collection of directories which contains ASP.NET Core JSON configuration Files.";
            configDirsOption.Aliases.Add("-cd");

            var outputDirOption = new Option<DirectoryInfo>("--output-dir");
            outputDirOption.Description = "Output directory for the generated properties files.";
            outputDirOption.Aliases.Add("-od");
            outputDirOption.DefaultValueFactory = _ => new DirectoryInfo(PropsGenDefaults.OutputDirectory);

            var outputFileNameOption = new Option<string>("--output-filename");
            outputFileNameOption.Description = "Generate properties file name.";
            outputFileNameOption.Aliases.Add("-of");
            outputFileNameOption.DefaultValueFactory = _ => PropsGenDefaults.OutputFilename;

            var envVarDelimiterOption = new Option<string>("--env-delimiter");
            envVarDelimiterOption.Description = "The environment variable delimiter of ':', ASP.NET Core default is '__'.";
            envVarDelimiterOption.Aliases.Add("-ed");
            envVarDelimiterOption.DefaultValueFactory = _ => PropsGenDefaults.EnvironmentVariableDelimiter;

            var envVarPrefixOption = new Option<string>("--env-prefix");
            envVarPrefixOption.Description = "The environment variable name prefix. ASP.NET Core parses configuration keys using either 'DOTNET_', 'ASPNETCORE_' or without any prefix.";
            envVarPrefixOption.Aliases.Add("-ep");
            envVarPrefixOption.DefaultValueFactory = _ => PropsGenDefaults.EnvironmentVariablePrefix;

            var keyExclusionRegexOption = new Option<string>("--key-exclusion-regex");
            keyExclusionRegexOption.Description = "Key Exclusion Regex Pattern to exclude matched key from being generated in .properties file.";
            keyExclusionRegexOption.Aliases.Add("-ker");
            keyExclusionRegexOption.DefaultValueFactory = _ => PropsGenDefaults.KeyExclusionRegex;

            var tokenizeOption = new Option<bool>("--tokenize");
            tokenizeOption.Description = "Should generates the properties values as tokens?";
            tokenizeOption.Aliases.Add("-t");
            tokenizeOption.DefaultValueFactory = _ => PropsGenDefaults.ShouldTokenize;

            var tokenizePrefixOption = new Option<string>("--tokenize-prefix");
            tokenizePrefixOption.Description = "Token prefix.";
            tokenizePrefixOption.Aliases.Add("-tp");
            tokenizePrefixOption.DefaultValueFactory = _ => PropsGenDefaults.TokenPrefix;

            var tokenizeSuffixOption = new Option<string>("--tokenize-suffix");
            tokenizeSuffixOption.Description = "Token suffix.";
            tokenizeSuffixOption.Aliases.Add("-ts");
            tokenizeSuffixOption.DefaultValueFactory = _ => PropsGenDefaults.TokenSuffix;

            command.Options.Add(configDirsOption);
            command.Options.Add(configFilesOption);
            command.Options.Add(outputDirOption);
            command.Options.Add(outputFileNameOption);
            command.Options.Add(envVarPrefixOption);
            command.Options.Add(envVarDelimiterOption);
            command.Options.Add(keyExclusionRegexOption);
            command.Options.Add(tokenizeOption);
            command.Options.Add(tokenizePrefixOption);
            command.Options.Add(tokenizeSuffixOption);

            command.Validators.Add(result =>
            {
                var configFiles = result.GetValue(configFilesOption);
                var configDirs = result.GetValue(configDirsOption);

                var hasFiles = configFiles is not null && configFiles.Length > 0;
                var hasDirs = configDirs is not null && configDirs.Length > 0;

                if (!hasFiles && !hasDirs)
                {
                    result.AddError("At least one of --config-dir or --config-file must be provided.");
                }
            });

            command.SetAction(parseResult =>
            {
                var configFiles = parseResult.GetValue(configFilesOption) ?? Array.Empty<FileInfo>();
                var configDirs = parseResult.GetValue(configDirsOption) ?? Array.Empty<DirectoryInfo>();
                var outputDir = parseResult.GetValue(outputDirOption)!;
                var outputFile = parseResult.GetValue(outputFileNameOption)!;
                var envVarPrefix = parseResult.GetValue(envVarPrefixOption)!;
                var envVarDelimiter = parseResult.GetValue(envVarDelimiterOption)!;
                var shouldTokenize = parseResult.GetValue(tokenizeOption);
                var tokenizePrefix = parseResult.GetValue(tokenizePrefixOption)!;
                var tokenizeSuffix = parseResult.GetValue(tokenizeSuffixOption)!;
                var keyExclusionRegex = parseResult.GetValue(keyExclusionRegexOption)!;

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

        internal void Generate(PropsGenOptions propsGenOptions)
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
                    data.Add(normalizedKey, value ?? string.Empty);
                    data.AddRange(GetChildConfigs(configurationSection.GetChildren(), propsGenOptions));
                }
            }

            return data;
        }
    }
}
