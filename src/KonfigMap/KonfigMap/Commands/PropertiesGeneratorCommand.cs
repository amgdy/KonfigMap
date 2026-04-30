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
    internal class PropertiesGeneratorCommand
    {
        private readonly ILogger<PropertiesGeneratorCommand> _logger;

        public RootCommand Command { get; set; }

        public PropertiesGeneratorCommand(ILogger<PropertiesGeneratorCommand> logger)
        {
            _logger = logger;

            var command = new RootCommand("konfigmap v2 - Generate Kubernetes ConfigMap-compatible .properties files from ASP.NET Core JSON configuration.");

            // === Primary options (simple, most-used) ===

            var inputFilesOption = new Option<FileInfo[]>("--input-file");
            inputFilesOption.Description = "One or more JSON configuration file paths to process.";
            inputFilesOption.Aliases.Add("-f");

            var inputDirsOption = new Option<DirectoryInfo[]>("--input-dir");
            inputDirsOption.Description = "One or more directories to scan recursively for JSON configuration files.";
            inputDirsOption.Aliases.Add("-d");

            var outputDirOption = new Option<DirectoryInfo>("--output-dir");
            outputDirOption.Description = "Output directory for the generated file.";
            outputDirOption.Aliases.Add("-o");
            outputDirOption.DefaultValueFactory = _ => new DirectoryInfo(PropsGenDefaults.OutputDirectory);

            var outputFileOption = new Option<string>("--output-file");
            outputFileOption.Description = "Output filename (written inside --output-dir).";
            outputFileOption.Aliases.Add("-O");
            outputFileOption.DefaultValueFactory = _ => PropsGenDefaults.OutputFilename;

            // === Key transformation options ===

            var separatorOption = new Option<string>("--separator");
            separatorOption.Description = "Character(s) to replace ':' in hierarchical keys. ASP.NET Core uses '__' for env vars.";
            separatorOption.Aliases.Add("-s");
            separatorOption.DefaultValueFactory = _ => PropsGenDefaults.Separator;

            var prefixOption = new Option<string>("--prefix");
            prefixOption.Description = "Prefix prepended to every key (e.g. 'DOTNET_', 'ASPNETCORE_').";
            prefixOption.Aliases.Add("-p");
            prefixOption.DefaultValueFactory = _ => PropsGenDefaults.Prefix;

            // === Filtering options ===

            var excludeOption = new Option<string>("--exclude");
            excludeOption.Description = "Regex pattern — keys matching this are excluded from output.";
            excludeOption.Aliases.Add("-e");
            excludeOption.DefaultValueFactory = _ => PropsGenDefaults.ExcludePattern;

            var includeOption = new Option<string>("--include");
            includeOption.Description = "Regex pattern — only keys matching this are included in output.";
            includeOption.Aliases.Add("-i");
            includeOption.DefaultValueFactory = _ => PropsGenDefaults.IncludePattern;

            // === Tokenization options (advanced, for CI/CD) ===

            var tokenizeOption = new Option<bool>("--tokenize");
            tokenizeOption.Description = "Replace values with tokenized placeholders for CI/CD variable substitution.";
            tokenizeOption.Aliases.Add("-t");
            tokenizeOption.DefaultValueFactory = _ => PropsGenDefaults.ShouldTokenize;

            var tokenPrefixOption = new Option<string>("--token-prefix");
            tokenPrefixOption.Description = "Opening delimiter for tokens (e.g. '$(' → '$(KEY)').";
            tokenPrefixOption.DefaultValueFactory = _ => PropsGenDefaults.TokenPrefix;

            var tokenSuffixOption = new Option<string>("--token-suffix");
            tokenSuffixOption.Description = "Closing delimiter for tokens (e.g. ')' → '$(KEY)').";
            tokenSuffixOption.DefaultValueFactory = _ => PropsGenDefaults.TokenSuffix;

            // === Output control options ===

            var leafOnlyOption = new Option<bool>("--leaf-only");
            leafOnlyOption.Description = "Emit only leaf (terminal) values, skipping parent/section keys.";
            leafOnlyOption.DefaultValueFactory = _ => PropsGenDefaults.LeafOnly;

            var sortKeysOption = new Option<bool>("--sort-keys");
            sortKeysOption.Description = "Sort output keys alphabetically.";
            sortKeysOption.DefaultValueFactory = _ => PropsGenDefaults.SortKeys;

            var dryRunOption = new Option<bool>("--dry-run");
            dryRunOption.Description = "Print output to stdout without writing a file.";
            dryRunOption.DefaultValueFactory = _ => PropsGenDefaults.DryRun;

            var verboseOption = new Option<bool>("--verbose");
            verboseOption.Description = "Enable verbose (debug-level) logging for detailed traceability.";
            verboseOption.Aliases.Add("-v");
            verboseOption.DefaultValueFactory = _ => false;

            // Register options in logical order
            command.Options.Add(inputFilesOption);
            command.Options.Add(inputDirsOption);
            command.Options.Add(outputDirOption);
            command.Options.Add(outputFileOption);
            command.Options.Add(separatorOption);
            command.Options.Add(prefixOption);
            command.Options.Add(excludeOption);
            command.Options.Add(includeOption);
            command.Options.Add(tokenizeOption);
            command.Options.Add(tokenPrefixOption);
            command.Options.Add(tokenSuffixOption);
            command.Options.Add(leafOnlyOption);
            command.Options.Add(sortKeysOption);
            command.Options.Add(dryRunOption);
            command.Options.Add(verboseOption);

            command.Validators.Add(result =>
            {
                var inputFiles = result.GetValue(inputFilesOption);
                var inputDirs = result.GetValue(inputDirsOption);

                var hasFiles = inputFiles is not null && inputFiles.Length > 0;
                var hasDirs = inputDirs is not null && inputDirs.Length > 0;

                if (!hasFiles && !hasDirs)
                {
                    result.AddError("At least one of --input-file (-f) or --input-dir (-d) must be provided.");
                }
            });

            command.SetAction(parseResult =>
            {
                var verbose = parseResult.GetValue(verboseOption);
                if (verbose)
                {
                    Program.LevelSwitch.MinimumLevel = Serilog.Events.LogEventLevel.Debug;
                }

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
            // Security: Validate output filename doesn't escape the output directory
            ValidateOutputFilename(propsGenOptions.OutputFilename);

            _logger.LogDebug("Options: Separator={Separator}, Prefix={Prefix}, Tokenize={Tokenize}, LeafOnly={LeafOnly}, SortKeys={SortKeys}, DryRun={DryRun}",
                propsGenOptions.Separator, propsGenOptions.Prefix, propsGenOptions.ShouldTokenize, propsGenOptions.LeafOnly, propsGenOptions.SortKeys, propsGenOptions.DryRun);
            _logger.LogDebug("Options: OutputDir={OutputDir}, OutputFile={OutputFile}",
                propsGenOptions.OutputDirectory.FullName, propsGenOptions.OutputFilename);
            if (!string.IsNullOrWhiteSpace(propsGenOptions.ExcludePattern))
                _logger.LogDebug("Options: ExcludePattern={ExcludePattern}", propsGenOptions.ExcludePattern);
            if (!string.IsNullOrWhiteSpace(propsGenOptions.IncludePattern))
                _logger.LogDebug("Options: IncludePattern={IncludePattern}", propsGenOptions.IncludePattern);

            var configurationBuilder = new ConfigurationBuilder();

            foreach (FileInfo file in propsGenOptions.InputFiles)
            {
                if (file.Exists)
                {
                    _logger.LogInformation("⚙️ Adding config file: {File}", file.FullName);
                    configurationBuilder.AddJsonFile(file.FullName, false, false);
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
                        configurationBuilder.AddJsonFile(jsonFile.FullName, false, false);
                    }
                }
                else
                {
                    _logger.LogWarning("⚠️ Directory not found: {Directory}", dir.FullName);
                }
            }

            var configuration = configurationBuilder.Build();

            // Performance: Pre-compile regex patterns once instead of per-key
            var excludeRegex = !string.IsNullOrWhiteSpace(propsGenOptions.ExcludePattern)
                ? new Regex(propsGenOptions.ExcludePattern, RegexOptions.Compiled, TimeSpan.FromMilliseconds(PropsGenDefaults.RegexTimeoutMilliseconds))
                : null;
            var includeRegex = !string.IsNullOrWhiteSpace(propsGenOptions.IncludePattern)
                ? new Regex(propsGenOptions.IncludePattern, RegexOptions.Compiled, TimeSpan.FromMilliseconds(PropsGenDefaults.RegexTimeoutMilliseconds))
                : null;

            var configs = configuration.GetChildren();
            var data = GetChildConfigs(configs, propsGenOptions, excludeRegex, includeRegex);

            _logger.LogDebug("Total keys generated: {Count}", data.Count);

            if (propsGenOptions.SortKeys)
            {
                data = data.OrderBy(kvp => kvp.Key).ToDictionary(kvp => kvp.Key, kvp => kvp.Value);
            }

            if (propsGenOptions.DryRun)
            {
                _logger.LogInformation("🔍 Dry run - generated output:");
                foreach (var config in data)
                {
                    Console.WriteLine($"{config.Key}=\"{EscapeEnvValue(config.Value)}\"");
                }
                return;
            }

            // Avoid leaking secrets (connection strings, tokens) into logs by default.
            // Log only key names at Information; full key=value pairs are emitted only at Debug.
            _logger.LogInformation("Generated {Count} configuration entries.", data.Count);
            foreach (var config in data)
            {
                _logger.LogDebug("{Key}=\"{Value}\"", config.Key, EscapeEnvValue(config.Value));
            }

            if (!propsGenOptions.OutputDirectory.Exists)
            {
                propsGenOptions.OutputDirectory.Create();
            }

            var propsFilePath = Path.Combine(propsGenOptions.OutputDirectory.FullName, propsGenOptions.OutputFilename);

            // Write directly to file without BOM (many .env parsers treat BOM as part of the first key)
            using (var writer = new StreamWriter(propsFilePath, false, new UTF8Encoding(false)))
            {
                foreach (var config in data)
                {
                    writer.WriteLine($"{config.Key}=\"{EscapeEnvValue(config.Value)}\"");
                }
            }

            _logger.LogInformation("✅ Properties file generated at: {File}", propsFilePath);
        }

        private static void ValidateOutputFilename(string outputFilename)
        {
            if (string.IsNullOrWhiteSpace(outputFilename))
            {
                throw new ArgumentException("Output filename cannot be empty.", nameof(outputFilename));
            }

            // Reject rooted paths and path separators; allow benign filenames such as "my..env".
            if (Path.IsPathRooted(outputFilename) ||
                outputFilename.Contains(Path.DirectorySeparatorChar) ||
                outputFilename.Contains(Path.AltDirectorySeparatorChar))
            {
                throw new ArgumentException(
                    "Output filename must be a simple filename without path separators or rooted path components.",
                    nameof(outputFilename));
            }

            // Verify the resolved filename matches the input (catches path components and normalization issues).
            var resolvedName = Path.GetFileName(outputFilename);
            if (!string.Equals(resolvedName, outputFilename, StringComparison.Ordinal))
            {
                throw new ArgumentException(
                    "Output filename must be a simple filename without path components.",
                    nameof(outputFilename));
            }
        }

        /// <summary>
        /// Escapes a value for safe inclusion in a double-quoted .env entry.
        /// Handles backslashes, double quotes, and newlines.
        /// </summary>
        internal static string EscapeEnvValue(string value)
        {
            if (string.IsNullOrEmpty(value))
                return value;

            return value
                .Replace("\\", "\\\\")
                .Replace("\"", "\\\"")
                .Replace("\n", "\\n")
                .Replace("\r", "\\r");
        }

        private Dictionary<string, string> GetChildConfigs(IEnumerable<IConfigurationSection> configurationSections, PropsGenOptions propsGenOptions, Regex? excludeRegex, Regex? includeRegex)
        {
            var data = new Dictionary<string, string>();

            foreach (var configurationSection in configurationSections)
            {
                var normalizedKey = $"{propsGenOptions.Prefix}{configurationSection.Path.Replace(":", propsGenOptions.Separator).Replace(".", propsGenOptions.Separator)}";
                var children = configurationSection.GetChildren().ToList();
                var isLeaf = children.Count == 0;

                // Skip non-leaf nodes when leaf-only mode is enabled
                if (propsGenOptions.LeafOnly && !isLeaf)
                {
                    data.AddRange(GetChildConfigs(children, propsGenOptions, excludeRegex, includeRegex));
                    continue;
                }

                // Apply exclusion pattern
                if (excludeRegex is not null)
                {
                    try
                    {
                        if (excludeRegex.IsMatch(normalizedKey))
                        {
                            _logger.LogWarning("❌ Key excluded (matched --exclude pattern): {Key}", normalizedKey);
                            continue;
                        }
                    }
                    catch (RegexMatchTimeoutException)
                    {
                        _logger.LogWarning("⚠️ Regex timeout evaluating exclude pattern for key: {Key}. Skipping exclusion check.", normalizedKey);
                    }
                }

                // Apply inclusion pattern
                if (includeRegex is not null)
                {
                    try
                    {
                        if (!includeRegex.IsMatch(normalizedKey))
                        {
                            _logger.LogDebug("⏭️ Key skipped (did not match --include pattern): {Key}", normalizedKey);
                            continue;
                        }
                    }
                    catch (RegexMatchTimeoutException)
                    {
                        _logger.LogError("⚠️ Regex timeout evaluating include pattern for key: {Key}. Excluding key as a fail-safe.", normalizedKey);
                        continue;
                    }
                }

                var value = configurationSection.Value;
                if (propsGenOptions.ShouldTokenize)
                {
                    value = $"{propsGenOptions.TokenPrefix}{normalizedKey}{propsGenOptions.TokenSuffix}";
                }

                data.Add(normalizedKey, value ?? string.Empty);

                if (!isLeaf)
                {
                    data.AddRange(GetChildConfigs(children, propsGenOptions, excludeRegex, includeRegex));
                }
            }

            return data;
        }
    }
}
