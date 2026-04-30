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

            var command = new Command("generate", "Generates Kubernetes ConfigMap-compatible properties files from ASP.NET Core JSON configuration files.");

            var inputFilesOption = new Option<FileInfo[]>("--input-file");
            inputFilesOption.Description = "One or more ASP.NET Core JSON configuration file paths to process.";
            inputFilesOption.Aliases.Add("-f");

            var inputDirsOption = new Option<DirectoryInfo[]>("--input-dir");
            inputDirsOption.Description = "One or more directories to scan for ASP.NET Core JSON configuration files (recursive).";
            inputDirsOption.Aliases.Add("-d");

            var outputDirOption = new Option<DirectoryInfo>("--output-dir");
            outputDirOption.Description = "Directory where the generated properties file will be written.";
            outputDirOption.Aliases.Add("-o");
            outputDirOption.DefaultValueFactory = _ => new DirectoryInfo(PropsGenDefaults.OutputDirectory);

            var outputFileOption = new Option<string>("--output-file");
            outputFileOption.Description = "Name of the generated properties file (e.g., env.properties).";
            outputFileOption.Aliases.Add("-O");
            outputFileOption.DefaultValueFactory = _ => PropsGenDefaults.OutputFilename;

            var separatorOption = new Option<string>("--separator");
            separatorOption.Description = "Separator used to replace ':' in hierarchical keys. ASP.NET Core uses '__' by default for environment variables.";
            separatorOption.Aliases.Add("-s");
            separatorOption.DefaultValueFactory = _ => PropsGenDefaults.Separator;

            var prefixOption = new Option<string>("--prefix");
            prefixOption.Description = "Prefix prepended to each generated key (e.g., 'DOTNET_', 'ASPNETCORE_'). Useful for namespacing environment variables.";
            prefixOption.Aliases.Add("-p");
            prefixOption.DefaultValueFactory = _ => PropsGenDefaults.Prefix;

            var excludeOption = new Option<string>("--exclude");
            excludeOption.Description = "Regex pattern to exclude keys from output. Keys matching this pattern will be skipped.";
            excludeOption.Aliases.Add("-e");
            excludeOption.DefaultValueFactory = _ => PropsGenDefaults.ExcludePattern;

            var includeOption = new Option<string>("--include");
            includeOption.Description = "Regex pattern to include only matching keys in output. When specified, only keys matching this pattern are emitted.";
            includeOption.Aliases.Add("-i");
            includeOption.DefaultValueFactory = _ => PropsGenDefaults.IncludePattern;

            var tokenizeOption = new Option<bool>("--tokenize");
            tokenizeOption.Description = "Replace actual values with tokenized placeholders (useful for CI/CD variable substitution).";
            tokenizeOption.Aliases.Add("-t");
            tokenizeOption.DefaultValueFactory = _ => PropsGenDefaults.ShouldTokenize;

            var tokenPrefixOption = new Option<string>("--token-prefix");
            tokenPrefixOption.Description = "Prefix for tokenized placeholders (e.g., '$(' produces '$(KEY)').";
            tokenPrefixOption.DefaultValueFactory = _ => PropsGenDefaults.TokenPrefix;

            var tokenSuffixOption = new Option<string>("--token-suffix");
            tokenSuffixOption.Description = "Suffix for tokenized placeholders (e.g., ')' produces '$(KEY)').";
            tokenSuffixOption.DefaultValueFactory = _ => PropsGenDefaults.TokenSuffix;

            var leafOnlyOption = new Option<bool>("--leaf-only");
            leafOnlyOption.Description = "Output only leaf (terminal) configuration values, excluding parent/section keys.";
            leafOnlyOption.DefaultValueFactory = _ => PropsGenDefaults.LeafOnly;

            var sortKeysOption = new Option<bool>("--sort-keys");
            sortKeysOption.Description = "Sort output keys alphabetically.";
            sortKeysOption.DefaultValueFactory = _ => PropsGenDefaults.SortKeys;

            var dryRunOption = new Option<bool>("--dry-run");
            dryRunOption.Description = "Preview the generated output without writing to a file.";
            dryRunOption.DefaultValueFactory = _ => PropsGenDefaults.DryRun;

            command.Options.Add(inputDirsOption);
            command.Options.Add(inputFilesOption);
            command.Options.Add(outputDirOption);
            command.Options.Add(outputFileOption);
            command.Options.Add(prefixOption);
            command.Options.Add(separatorOption);
            command.Options.Add(excludeOption);
            command.Options.Add(includeOption);
            command.Options.Add(tokenizeOption);
            command.Options.Add(tokenPrefixOption);
            command.Options.Add(tokenSuffixOption);
            command.Options.Add(leafOnlyOption);
            command.Options.Add(sortKeysOption);
            command.Options.Add(dryRunOption);

            command.Validators.Add(result =>
            {
                var inputFiles = result.GetValue(inputFilesOption);
                var inputDirs = result.GetValue(inputDirsOption);

                var hasFiles = inputFiles is not null && inputFiles.Length > 0;
                var hasDirs = inputDirs is not null && inputDirs.Length > 0;

                if (!hasFiles && !hasDirs)
                {
                    result.AddError("At least one of --input-dir (-d) or --input-file (-f) must be provided.");
                }
            });

            command.SetAction(parseResult =>
            {
                var inputFiles = parseResult.GetValue(inputFilesOption) ?? [];
                var inputDirs = parseResult.GetValue(inputDirsOption) ?? [];
                var outputDir = parseResult.GetValue(outputDirOption)!;
                var outputFile = parseResult.GetValue(outputFileOption)!;
                var prefix = parseResult.GetValue(prefixOption)!;
                var separator = parseResult.GetValue(separatorOption)!;
                var shouldTokenize = parseResult.GetValue(tokenizeOption);
                var tokenPrefix = parseResult.GetValue(tokenPrefixOption)!;
                var tokenSuffix = parseResult.GetValue(tokenSuffixOption)!;
                var excludePattern = parseResult.GetValue(excludeOption)!;
                var includePattern = parseResult.GetValue(includeOption)!;
                var leafOnly = parseResult.GetValue(leafOnlyOption);
                var sortKeys = parseResult.GetValue(sortKeysOption);
                var dryRun = parseResult.GetValue(dryRunOption);

                var options = new PropsGenOptions
                {
                    InputFiles = [.. inputFiles],
                    InputDirectories = [.. inputDirs],
                    OutputDirectory = outputDir,
                    OutputFilename = outputFile,
                    Separator = separator,
                    Prefix = prefix,
                    ShouldTokenize = shouldTokenize,
                    TokenPrefix = tokenPrefix,
                    TokenSuffix = tokenSuffix,
                    ExcludePattern = excludePattern,
                    IncludePattern = includePattern,
                    LeafOnly = leafOnly,
                    SortKeys = sortKeys,
                    DryRun = dryRun
                };

                Generate(options);
            });

            Command = command;
        }

        internal void Generate(PropsGenOptions propsGenOptions)
        {
            var configurationBuilder = new ConfigurationBuilder();

            foreach (FileInfo file in propsGenOptions.InputFiles)
            {
                if (file.Exists)
                {
                    _logger.LogInformation("⚙️ Adding config file: {File}", file.FullName);
                    configurationBuilder.AddJsonFile(file.FullName, false, true);
                }
                else
                {
                    _logger.LogWarning("⚠️ File not found: {File}", file.FullName);
                }
            }

            foreach (DirectoryInfo dir in propsGenOptions.InputDirectories)
            {
                if (dir.Exists)
                {
                    _logger.LogInformation("📂 Scanning directory: {Directory}", dir.FullName);
                    var jsonFiles = dir.GetFiles("*.json", SearchOption.AllDirectories);
                    foreach (FileInfo jsonFile in jsonFiles)
                    {
                        _logger.LogInformation("  ⚙️ Adding config file: {File}", jsonFile.FullName);
                        configurationBuilder.AddJsonFile(jsonFile.FullName, false, true);
                    }
                }
                else
                {
                    _logger.LogWarning("⚠️ Directory not found: {Directory}", dir.FullName);
                }
            }

            var configuration = configurationBuilder.Build();

            var configs = configuration.GetChildren();
            var data = GetChildConfigs(configs, propsGenOptions);

            if (propsGenOptions.SortKeys)
            {
                data = data.OrderBy(kvp => kvp.Key).ToDictionary(kvp => kvp.Key, kvp => kvp.Value);
            }

            if (propsGenOptions.DryRun)
            {
                _logger.LogInformation("🔍 Dry run - generated output:");
                foreach (var config in data)
                {
                    Console.WriteLine($"{config.Key}={config.Value}");
                }
                return;
            }

            foreach (var config in data)
            {
                _logger.LogInformation("{Key}={Value}", config.Key, config.Value);
            }

            if (!propsGenOptions.OutputDirectory.Exists)
            {
                propsGenOptions.OutputDirectory.Create();
            }

            var propsFilePath = Path.Combine(propsGenOptions.OutputDirectory.FullName, propsGenOptions.OutputFilename);
            var contents = new StringBuilder();

            foreach (var config in data)
            {
                contents.AppendLine($"{config.Key}={config.Value}");
            }

            File.WriteAllText(propsFilePath, contents.ToString(), Encoding.UTF8);
            _logger.LogInformation("✅ Properties file generated at: {File}", propsFilePath);
        }

        private Dictionary<string, string> GetChildConfigs(IEnumerable<IConfigurationSection> configurationSections, PropsGenOptions propsGenOptions)
        {
            var data = new Dictionary<string, string>();

            foreach (var configurationSection in configurationSections)
            {
                var normalizedKey = $"{propsGenOptions.Prefix}{configurationSection.Path.Replace(":", propsGenOptions.Separator)}";
                var children = configurationSection.GetChildren().ToList();
                var isLeaf = children.Count == 0;

                // Skip non-leaf nodes when leaf-only mode is enabled
                if (propsGenOptions.LeafOnly && !isLeaf)
                {
                    data.AddRange(GetChildConfigs(children, propsGenOptions));
                    continue;
                }

                // Apply exclusion pattern
                if (!string.IsNullOrWhiteSpace(propsGenOptions.ExcludePattern) &&
                    Regex.IsMatch(normalizedKey, propsGenOptions.ExcludePattern, RegexOptions.None, TimeSpan.FromMilliseconds(PropsGenDefaults.RegexTimeoutMilliseconds)))
                {
                    _logger.LogWarning("❌ Key excluded (matched --exclude pattern): {Key}", normalizedKey);
                    continue;
                }

                // Apply inclusion pattern
                if (!string.IsNullOrWhiteSpace(propsGenOptions.IncludePattern) &&
                    !Regex.IsMatch(normalizedKey, propsGenOptions.IncludePattern, RegexOptions.None, TimeSpan.FromMilliseconds(PropsGenDefaults.RegexTimeoutMilliseconds)))
                {
                    _logger.LogWarning("⏭️ Key skipped (did not match --include pattern): {Key}", normalizedKey);
                    continue;
                }

                var value = configurationSection.Value;
                if (propsGenOptions.ShouldTokenize)
                {
                    value = $"{propsGenOptions.TokenPrefix}{normalizedKey}{propsGenOptions.TokenSuffix}";
                }

                data.Add(normalizedKey, value ?? string.Empty);

                if (!isLeaf)
                {
                    data.AddRange(GetChildConfigs(children, propsGenOptions));
                }
            }

            return data;
        }
    }
}
