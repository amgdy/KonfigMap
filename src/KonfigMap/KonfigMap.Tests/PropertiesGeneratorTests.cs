using KonfigMap.Commands;
using KonfigMap.Options;
using Microsoft.Extensions.Logging.Abstractions;

namespace KonfigMap.Tests;

public class PropertiesGeneratorTests : IDisposable
{
    private readonly string _testDataDir;
    private readonly string _outputDir;
    private readonly PropertiesGeneratorCommand _command;

    public PropertiesGeneratorTests()
    {
        _testDataDir = Path.Combine(AppContext.BaseDirectory, "TestData");
        _outputDir = Path.Combine(Path.GetTempPath(), "KonfigMapTests", Guid.NewGuid().ToString());
        Directory.CreateDirectory(_outputDir);
        _command = new PropertiesGeneratorCommand(NullLogger<PropertiesGeneratorCommand>.Instance);
    }

    public void Dispose()
    {
        if (Directory.Exists(_outputDir))
        {
            Directory.Delete(_outputDir, recursive: true);
        }
    }

    private PropsGenOptions CreateOptions(
        List<FileInfo>? inputFiles = null,
        List<DirectoryInfo>? inputDirs = null,
        string? separator = null,
        string? prefix = null,
        bool tokenize = false,
        string? tokenPrefix = null,
        string? tokenSuffix = null,
        string? excludePattern = null,
        string? includePattern = null,
        bool leafOnly = true,
        bool sortKeys = false,
        bool dryRun = false,
        string? outputFilename = null)
    {
        return new PropsGenOptions
        {
            InputFiles = inputFiles ?? [],
            InputDirectories = inputDirs ?? [],
            OutputDirectory = new DirectoryInfo(_outputDir),
            OutputFilename = outputFilename ?? "test.properties",
            Separator = separator ?? "__",
            Prefix = prefix ?? "",
            ShouldTokenize = tokenize,
            TokenPrefix = tokenPrefix ?? "$(",
            TokenSuffix = tokenSuffix ?? ")",
            ExcludePattern = excludePattern ?? "",
            IncludePattern = includePattern ?? "",
            LeafOnly = leafOnly,
            SortKeys = sortKeys,
            DryRun = dryRun
        };
    }

    private string GenerateAndRead(PropsGenOptions options)
    {
        _command.Generate(options);
        var outputFile = Path.Combine(_outputDir, options.OutputFilename);
        Assert.True(File.Exists(outputFile));
        return File.ReadAllText(outputFile);
    }

    #region Basic Input/Output Tests

    [Fact]
    public void Generate_FromInputDir_ProducesPropertiesFile()
    {
        var options = CreateOptions(inputDirs: [new DirectoryInfo(_testDataDir)]);
        var content = GenerateAndRead(options);

        // Verify output contains keys from multiple files in the directory
        Assert.Contains("Logging__LogLevel__Default=\"Information\"", content);
        Assert.Contains("AppSettings__ApiUrl=\"https://api.example.com\"", content);
        Assert.Contains("Feature__Enabled=\"true\"", content);
        // Connection string present (may be from any source file)
        Assert.Contains("ConnectionStrings__DefaultConnection=\"", content);
    }

    [Fact]
    public void Generate_FromInputFile_ProducesPropertiesFile()
    {
        var options = CreateOptions(inputFiles: [new FileInfo(Path.Combine(_testDataDir, "appsettings.json"))]);
        var content = GenerateAndRead(options);

        Assert.Contains("ConnectionStrings__DefaultConnection=\"Server=localhost;Database=mydb\"", content);
        Assert.DoesNotContain("Feature__Enabled", content);
    }

    [Fact]
    public void Generate_FromMultipleInputFiles_MergesConfiguration()
    {
        var options = CreateOptions(inputFiles: [
            new FileInfo(Path.Combine(_testDataDir, "appsettings.json")),
            new FileInfo(Path.Combine(_testDataDir, "additional.json"))
        ]);
        var content = GenerateAndRead(options);

        Assert.Contains("ConnectionStrings__DefaultConnection=\"Server=localhost;Database=mydb\"", content);
        Assert.Contains("Feature__Enabled=\"true\"", content);
    }

    [Fact]
    public void Generate_MissingFile_SkipsWithoutError()
    {
        var options = CreateOptions(inputFiles: [
            new FileInfo(Path.Combine(_testDataDir, "appsettings.json")),
            new FileInfo(Path.Combine(_testDataDir, "nonexistent.json"))
        ]);
        var content = GenerateAndRead(options);

        Assert.Contains("ConnectionStrings__DefaultConnection=\"Server=localhost;Database=mydb\"", content);
    }

    [Fact]
    public void Generate_CreatesOutputDirIfNotExists()
    {
        var newOutputDir = Path.Combine(_outputDir, "nested", "subdir");
        var options = CreateOptions(inputFiles: [new FileInfo(Path.Combine(_testDataDir, "additional.json"))]);
        options.OutputDirectory = new DirectoryInfo(newOutputDir);

        _command.Generate(options);

        var outputFile = Path.Combine(newOutputDir, "test.properties");
        Assert.True(File.Exists(outputFile));
    }

    #endregion

    #region Prefix Tests

    [Fact]
    public void Generate_WithPrefix_AddsPrefix()
    {
        var options = CreateOptions(
            inputFiles: [new FileInfo(Path.Combine(_testDataDir, "additional.json"))],
            prefix: "DOTNET_");
        var content = GenerateAndRead(options);

        Assert.Contains("DOTNET_Feature__Enabled=\"true\"", content);
        Assert.Contains("DOTNET_Feature__Name=\"TestFeature\"", content);
    }

    [Fact]
    public void Generate_WithAspNetCorePrefix_AddsPrefix()
    {
        var options = CreateOptions(
            inputFiles: [new FileInfo(Path.Combine(_testDataDir, "additional.json"))],
            prefix: "ASPNETCORE_");
        var content = GenerateAndRead(options);

        Assert.Contains("ASPNETCORE_Feature__Enabled=\"true\"", content);
    }

    #endregion

    #region Separator Tests

    [Fact]
    public void Generate_WithCustomSeparator_UsesSeparator()
    {
        var options = CreateOptions(
            inputFiles: [new FileInfo(Path.Combine(_testDataDir, "additional.json"))],
            separator: ".");
        var content = GenerateAndRead(options);

        Assert.Contains("Feature.Enabled=\"true\"", content);
        Assert.Contains("Feature.Name=\"TestFeature\"", content);
    }

    [Fact]
    public void Generate_WithDashSeparator_UsesDash()
    {
        var options = CreateOptions(
            inputFiles: [new FileInfo(Path.Combine(_testDataDir, "additional.json"))],
            separator: "-");
        var content = GenerateAndRead(options);

        Assert.Contains("Feature-Enabled=\"true\"", content);
    }

    [Fact]
    public void Generate_DeeplyNestedConfig_WithSeparator()
    {
        var options = CreateOptions(
            inputFiles: [new FileInfo(Path.Combine(_testDataDir, "nested-config.json"))],
            separator: "__");
        var content = GenerateAndRead(options);

        Assert.Contains("Application__Database__ConnectionPool__MinSize=\"5\"", content);
        Assert.Contains("Application__Database__ConnectionPool__MaxSize=\"100\"", content);
        Assert.Contains("Application__Cache__ConnectionString=\"redis.example.com:6379\"", content);
    }

    [Fact]
    public void Generate_DottedKeys_NormalizedWithDefaultSeparator()
    {
        var options = CreateOptions(
            inputFiles: [new FileInfo(Path.Combine(_testDataDir, "dotted-keys.json"))],
            separator: "__");
        var content = GenerateAndRead(options);

        // Dots in key names should be replaced with the separator
        Assert.Contains("Logging__LogLevel__Microsoft__AspNetCore=\"Warning\"", content);
        Assert.Contains("Logging__LogLevel__Microsoft__Hosting__Lifetime=\"Information\"", content);
        // Should NOT contain mixed separators
        Assert.DoesNotContain("Microsoft.AspNetCore", content);
        Assert.DoesNotContain("Microsoft.Hosting", content);
    }

    [Fact]
    public void Generate_DottedKeys_NormalizedWithDotSeparator()
    {
        var options = CreateOptions(
            inputFiles: [new FileInfo(Path.Combine(_testDataDir, "dotted-keys.json"))],
            separator: ".");
        var content = GenerateAndRead(options);

        // When separator is '.', dots in keys stay as dots (consistently)
        Assert.Contains("Logging.LogLevel.Microsoft.AspNetCore=\"Warning\"", content);
        Assert.Contains("Logging.LogLevel.Microsoft.Hosting.Lifetime=\"Information\"", content);
    }

    #endregion

    #region Tokenize Tests

    [Fact]
    public void Generate_WithTokenize_ProducesTokenValues()
    {
        var options = CreateOptions(
            inputFiles: [new FileInfo(Path.Combine(_testDataDir, "additional.json"))],
            tokenize: true);
        var content = GenerateAndRead(options);

        Assert.Contains("Feature__Enabled=\"$(Feature__Enabled)\"", content);
        Assert.Contains("Feature__Name=\"$(Feature__Name)\"", content);
    }

    [Fact]
    public void Generate_WithCustomTokenPrefixSuffix_UsesCustomTokens()
    {
        var options = CreateOptions(
            inputFiles: [new FileInfo(Path.Combine(_testDataDir, "additional.json"))],
            tokenize: true,
            tokenPrefix: "#{",
            tokenSuffix: "}#");
        var content = GenerateAndRead(options);

        Assert.Contains("Feature__Enabled=\"#{Feature__Enabled}#\"", content);
        Assert.Contains("Feature__Name=\"#{Feature__Name}#\"", content);
    }

    [Fact]
    public void Generate_TokenizeWithPrefix_IncludesPrefixInToken()
    {
        var options = CreateOptions(
            inputFiles: [new FileInfo(Path.Combine(_testDataDir, "additional.json"))],
            tokenize: true,
            prefix: "APP_");
        var content = GenerateAndRead(options);

        Assert.Contains("APP_Feature__Enabled=\"$(APP_Feature__Enabled)\"", content);
    }

    #endregion

    #region Exclude Pattern Tests

    [Fact]
    public void Generate_WithExcludePattern_ExcludesMatchedKeys()
    {
        var options = CreateOptions(
            inputFiles: [new FileInfo(Path.Combine(_testDataDir, "appsettings.json"))],
            excludePattern: "Logging.*");
        var content = GenerateAndRead(options);

        Assert.DoesNotContain("Logging", content);
        Assert.Contains("ConnectionStrings__DefaultConnection", content);
        Assert.Contains("AppSettings__ApiUrl", content);
    }

    [Fact]
    public void Generate_WithExcludePattern_ExcludesMultipleSections()
    {
        var options = CreateOptions(
            inputFiles: [new FileInfo(Path.Combine(_testDataDir, "microservice-config.json"))],
            excludePattern: "(Messaging|Telemetry).*");
        var content = GenerateAndRead(options);

        Assert.DoesNotContain("Messaging", content);
        Assert.DoesNotContain("Telemetry", content);
        Assert.Contains("Service__Name=\"OrderService\"", content);
    }

    #endregion

    #region Include Pattern Tests

    [Fact]
    public void Generate_WithIncludePattern_OnlyIncludesMatched()
    {
        var options = CreateOptions(
            inputFiles: [new FileInfo(Path.Combine(_testDataDir, "appsettings.json"))],
            includePattern: "ConnectionStrings.*");
        var content = GenerateAndRead(options);

        Assert.Contains("ConnectionStrings__DefaultConnection", content);
        Assert.DoesNotContain("Logging", content);
        Assert.DoesNotContain("AppSettings", content);
    }

    [Fact]
    public void Generate_WithIncludePattern_ServiceOnly()
    {
        var options = CreateOptions(
            inputFiles: [new FileInfo(Path.Combine(_testDataDir, "microservice-config.json"))],
            includePattern: "Service.*");
        var content = GenerateAndRead(options);

        Assert.Contains("Service__Name=\"OrderService\"", content);
        Assert.Contains("Service__Port=\"8080\"", content);
        Assert.DoesNotContain("Messaging", content);
    }

    [Fact]
    public void Generate_WithBothIncludeAndExclude_AppliesBoth()
    {
        var options = CreateOptions(
            inputFiles: [new FileInfo(Path.Combine(_testDataDir, "microservice-config.json"))],
            includePattern: "Service.*",
            excludePattern: ".*HealthCheck.*");
        var content = GenerateAndRead(options);

        Assert.Contains("Service__Name=\"OrderService\"", content);
        Assert.Contains("Service__Port=\"8080\"", content);
        Assert.DoesNotContain("HealthCheck", content);
    }

    #endregion

    #region LeafOnly Tests

    [Fact]
    public void Generate_LeafOnlyTrue_ExcludesParentKeys()
    {
        var options = CreateOptions(
            inputFiles: [new FileInfo(Path.Combine(_testDataDir, "additional.json"))],
            leafOnly: true);
        var content = GenerateAndRead(options);

        // Should have leaf values
        Assert.Contains("Feature__Enabled=\"true\"", content);
        Assert.Contains("Feature__Name=\"TestFeature\"", content);
        // Should NOT have parent keys with empty values
        Assert.DoesNotContain("Feature=", content);
    }

    [Fact]
    public void Generate_LeafOnlyFalse_IncludesParentKeys()
    {
        var options = CreateOptions(
            inputFiles: [new FileInfo(Path.Combine(_testDataDir, "additional.json"))],
            leafOnly: false);
        var content = GenerateAndRead(options);

        // Should have both parent and leaf keys
        Assert.Contains("Feature=\"\"", content);
        Assert.Contains("Feature__Enabled=\"true\"", content);
        Assert.Contains("Feature__Name=\"TestFeature\"", content);
    }

    [Fact]
    public void Generate_LeafOnlyTrue_DeeplyNested()
    {
        var options = CreateOptions(
            inputFiles: [new FileInfo(Path.Combine(_testDataDir, "nested-config.json"))],
            leafOnly: true);
        var content = GenerateAndRead(options);

        // Should contain leaf values
        Assert.Contains("Application__Database__Host=\"db.example.com\"", content);
        Assert.Contains("Application__Database__ConnectionPool__MinSize=\"5\"", content);
        // Should not contain parent-only keys as standalone entries
        Assert.DoesNotContain($"Application__Database__ConnectionPool={Environment.NewLine}", content);
    }

    #endregion

    #region SortKeys Tests

    [Fact]
    public void Generate_WithSortKeys_OutputIsSorted()
    {
        var options = CreateOptions(
            inputFiles: [new FileInfo(Path.Combine(_testDataDir, "appsettings.json"))],
            sortKeys: true);
        var content = GenerateAndRead(options);

        var lines = content.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        var keys = lines.Select(l => l.Split('=')[0]).ToArray();
        var sortedKeys = keys.OrderBy(k => k).ToArray();

        Assert.Equal(sortedKeys, keys);
    }

    [Fact]
    public void Generate_WithoutSortKeys_ProducesOutput()
    {
        var options = CreateOptions(
            inputFiles: [new FileInfo(Path.Combine(_testDataDir, "appsettings.json"))],
            sortKeys: false);
        var content = GenerateAndRead(options);

        // Just verify output is generated (order depends on config provider)
        var lines = content.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Assert.True(lines.Length > 0);
        Assert.Contains("ConnectionStrings__DefaultConnection=\"Server=localhost;Database=mydb\"", content);
    }

    #endregion

    #region DryRun Tests

    [Fact]
    public void Generate_WithDryRun_DoesNotWriteFile()
    {
        var options = CreateOptions(
            inputFiles: [new FileInfo(Path.Combine(_testDataDir, "additional.json"))],
            dryRun: true);

        _command.Generate(options);

        var outputFile = Path.Combine(_outputDir, "test.properties");
        Assert.False(File.Exists(outputFile));
    }

    #endregion

    #region Custom Output Filename Tests

    [Fact]
    public void Generate_WithCustomOutputFilename_UsesFilename()
    {
        var options = CreateOptions(
            inputFiles: [new FileInfo(Path.Combine(_testDataDir, "additional.json"))],
            outputFilename: "custom-name.properties");

        _command.Generate(options);

        var outputFile = Path.Combine(_outputDir, "custom-name.properties");
        Assert.True(File.Exists(outputFile));
    }

    #endregion

    #region Integration/Realistic Scenarios

    [Fact]
    public void Generate_RealisticMicroserviceConfig_ProducesExpectedOutput()
    {
        var options = CreateOptions(
            inputFiles: [new FileInfo(Path.Combine(_testDataDir, "microservice-config.json"))],
            prefix: "DOTNET_",
            excludePattern: ".*Password.*",
            sortKeys: true);
        var content = GenerateAndRead(options);

        // Password should be excluded
        Assert.DoesNotContain("Password", content);
        // Other keys should be present with prefix
        Assert.Contains("DOTNET_Service__Name=\"OrderService\"", content);
        Assert.Contains("DOTNET_Messaging__Host=\"rabbitmq.internal\"", content);
        Assert.Contains("DOTNET_Telemetry__Endpoint=\"https://otel.example.com:4317\"", content);
    }

    [Fact]
    public void Generate_TokenizeForAzureDevOps_ProducesExpectedTokens()
    {
        var options = CreateOptions(
            inputFiles: [new FileInfo(Path.Combine(_testDataDir, "microservice-config.json"))],
            tokenize: true,
            tokenPrefix: "#{",
            tokenSuffix: "}#",
            includePattern: "Service.*");
        var content = GenerateAndRead(options);

        Assert.Contains("Service__Name=\"#{Service__Name}#\"", content);
        Assert.Contains("Service__Port=\"#{Service__Port}#\"", content);
    }

    [Fact]
    public void Generate_CombinedPrefixSeparatorTokenize()
    {
        var options = CreateOptions(
            inputFiles: [new FileInfo(Path.Combine(_testDataDir, "additional.json"))],
            prefix: "APP_",
            separator: ".",
            tokenize: true);
        var content = GenerateAndRead(options);

        Assert.Contains("APP_Feature.Enabled=\"$(APP_Feature.Enabled)\"", content);
        Assert.Contains("APP_Feature.Name=\"$(APP_Feature.Name)\"", content);
    }

    #endregion

    #region ASP.NET Core Configuration Key Variants

    [Fact]
    public void Generate_SimpleScalarValues_ProducesCorrectOutput()
    {
        var options = CreateOptions(
            inputFiles: [new FileInfo(Path.Combine(_testDataDir, "all-key-variants.json"))],
            includePattern: "^Simple.*");
        var content = GenerateAndRead(options);

        Assert.Contains("SimpleString=\"hello\"", content);
        Assert.Contains("SimpleBoolean=\"True\"", content);
        Assert.Contains("SimpleInteger=\"42\"", content);
        Assert.Contains("SimpleFloat=\"3.14\"", content);
        // ASP.NET Core configuration represents JSON null as empty string
        Assert.Contains("SimpleNull=\"\"", content);
    }

    [Fact]
    public void Generate_EmptyStringValue_ProducesEmptyValue()
    {
        var options = CreateOptions(
            inputFiles: [new FileInfo(Path.Combine(_testDataDir, "all-key-variants.json"))],
            includePattern: "^EmptyString$");
        var content = GenerateAndRead(options);

        Assert.Contains("EmptyString=\"\"", content);
    }

    [Fact]
    public void Generate_SimpleArray_UsesIndexBasedKeys()
    {
        var options = CreateOptions(
            inputFiles: [new FileInfo(Path.Combine(_testDataDir, "all-key-variants.json"))],
            includePattern: "^StringArray__");
        var content = GenerateAndRead(options);

        // Arrays produce index-based keys: Array:0, Array:1, etc.
        Assert.Contains("StringArray__0=\"Apple\"", content);
        Assert.Contains("StringArray__1=\"Banana\"", content);
        Assert.Contains("StringArray__2=\"Cherry\"", content);
    }

    [Fact]
    public void Generate_UrlArray_UsesIndexBasedKeys()
    {
        var options = CreateOptions(
            inputFiles: [new FileInfo(Path.Combine(_testDataDir, "all-key-variants.json"))],
            includePattern: "^Urls__");
        var content = GenerateAndRead(options);

        Assert.Contains("Urls__0=\"https://localhost:5001\"", content);
        Assert.Contains("Urls__1=\"http://localhost:5000\"", content);
    }

    [Fact]
    public void Generate_ArrayOfObjects_ProducesIndexedNestedKeys()
    {
        var options = CreateOptions(
            inputFiles: [new FileInfo(Path.Combine(_testDataDir, "all-key-variants.json"))],
            includePattern: "^Endpoints__[0-9]");
        var content = GenerateAndRead(options);

        // Array of objects: Endpoints:0:Name, Endpoints:0:Url, etc.
        Assert.Contains("Endpoints__0__Name=\"Primary\"", content);
        Assert.Contains("Endpoints__0__Url=\"https://primary.example.com\"", content);
        Assert.Contains("Endpoints__0__Port=\"443\"", content);
        Assert.Contains("Endpoints__1__Name=\"Secondary\"", content);
        Assert.Contains("Endpoints__1__Url=\"https://secondary.example.com\"", content);
        Assert.Contains("Endpoints__1__Port=\"8443\"", content);
    }

    [Fact]
    public void Generate_DottedNamespaceKeys_NormalizesDotsToSeparator()
    {
        var options = CreateOptions(
            inputFiles: [new FileInfo(Path.Combine(_testDataDir, "all-key-variants.json"))],
            includePattern: "^Logging__");
        var content = GenerateAndRead(options);

        // "Microsoft.AspNetCore" key has a dot which is normalized to separator
        Assert.Contains("Logging__LogLevel__Microsoft__AspNetCore=\"Warning\"", content);
        Assert.Contains("Logging__LogLevel__Microsoft__Hosting__Lifetime=\"Information\"", content);
        Assert.Contains("Logging__LogLevel__System__Net__Http=\"Debug\"", content);
    }

    [Fact]
    public void Generate_DeeplyNestedObjectConfig_ProducesFullPaths()
    {
        var options = CreateOptions(
            inputFiles: [new FileInfo(Path.Combine(_testDataDir, "all-key-variants.json"))],
            includePattern: "^Kestrel__");
        var content = GenerateAndRead(options);

        Assert.Contains("Kestrel__Endpoints__Http__Url=\"http://0.0.0.0:5000\"", content);
        Assert.Contains("Kestrel__Endpoints__Https__Url=\"https://0.0.0.0:5001\"", content);
        Assert.Contains("Kestrel__Endpoints__Https__Certificate__Path=\"/app/certs/cert.pfx\"", content);
        Assert.Contains("Kestrel__Endpoints__Https__Certificate__Password=\"cert-password\"", content);
    }

    [Fact]
    public void Generate_BooleanAndIntegerValues_PreservesTypes()
    {
        var options = CreateOptions(
            inputFiles: [new FileInfo(Path.Combine(_testDataDir, "all-key-variants.json"))],
            includePattern: "^Identity__");
        var content = GenerateAndRead(options);

        Assert.Contains("Identity__Password__RequireDigit=\"True\"", content);
        Assert.Contains("Identity__Password__RequiredLength=\"8\"", content);
        Assert.Contains("Identity__Password__RequireNonAlphanumeric=\"True\"", content);
        Assert.Contains("Identity__Lockout__DefaultLockoutTimeSpan=\"00:05:00\"", content);
        Assert.Contains("Identity__Lockout__MaxFailedAccessAttempts=\"5\"", content);
    }

    [Fact]
    public void Generate_NestedArraysInObjects_ProducesCorrectPaths()
    {
        var options = CreateOptions(
            inputFiles: [new FileInfo(Path.Combine(_testDataDir, "all-key-variants.json"))],
            includePattern: "^Features__");
        var content = GenerateAndRead(options);

        Assert.Contains("Features__EnableSwagger=\"True\"", content);
        Assert.Contains("Features__Cors__AllowedOrigins__0=\"https://app.example.com\"", content);
        Assert.Contains("Features__Cors__AllowedOrigins__1=\"https://admin.example.com\"", content);
        Assert.Contains("Features__Cors__AllowedMethods__0=\"GET\"", content);
        Assert.Contains("Features__Cors__AllowedMethods__3=\"DELETE\"", content);
    }

    [Fact]
    public void Generate_ComplexSerilogConfig_HandlesAllPatterns()
    {
        var options = CreateOptions(
            inputFiles: [new FileInfo(Path.Combine(_testDataDir, "all-key-variants.json"))],
            includePattern: "^Serilog__");
        var content = GenerateAndRead(options);

        // Simple arrays
        Assert.Contains("Serilog__Using__0=\"Serilog.Sinks.Console\"", content);
        Assert.Contains("Serilog__Using__1=\"Serilog.Sinks.File\"", content);
        // Nested overrides
        Assert.Contains("Serilog__MinimumLevel__Default=\"Information\"", content);
        Assert.Contains("Serilog__MinimumLevel__Override__Microsoft=\"Warning\"", content);
        Assert.Contains("Serilog__MinimumLevel__Override__System=\"Error\"", content);
        // Array of objects with nested properties
        Assert.Contains("Serilog__WriteTo__0__Name=\"Console\"", content);
        Assert.Contains("Serilog__WriteTo__1__Name=\"File\"", content);
        Assert.Contains("Serilog__WriteTo__1__Args__path=\"/var/log/app.log\"", content);
        Assert.Contains("Serilog__WriteTo__1__Args__rollingInterval=\"Day\"", content);
    }

    [Fact]
    public void Generate_SpecialCharacterKeys_HandlesCorrectly()
    {
        var options = CreateOptions(
            inputFiles: [new FileInfo(Path.Combine(_testDataDir, "all-key-variants.json"))],
            includePattern: "^(Key|UPPERCASE|mixedCase)");
        var content = GenerateAndRead(options);

        // Dots in top-level keys are also normalized to separator
        Assert.Contains("Key__With__Dots=\"dots-value\"", content);
        // Dashes are preserved (they're valid in env vars)
        Assert.Contains("Key-With-Dashes=\"dashes-value\"", content);
        // Underscores are preserved
        Assert.Contains("Key_With_Underscores=\"underscores-value\"", content);
        // Spaces are preserved (though unusual)
        Assert.Contains("Key With Spaces=\"spaces-value\"", content);
        // Case is preserved
        Assert.Contains("UPPERCASE_KEY=\"uppercase-value\"", content);
        Assert.Contains("mixedCase_Key=\"mixed-value\"", content);
    }

    [Fact]
    public void Generate_ArrayOfObjects_WithCustomSeparator()
    {
        var options = CreateOptions(
            inputFiles: [new FileInfo(Path.Combine(_testDataDir, "all-key-variants.json"))],
            separator: ".",
            includePattern: "^Endpoints\\.[0-9]");
        var content = GenerateAndRead(options);

        Assert.Contains("Endpoints.0.Name=\"Primary\"", content);
        Assert.Contains("Endpoints.0.Url=\"https://primary.example.com\"", content);
        Assert.Contains("Endpoints.1.Name=\"Secondary\"", content);
    }

    [Fact]
    public void Generate_ArrayKeys_WithPrefix()
    {
        var options = CreateOptions(
            inputFiles: [new FileInfo(Path.Combine(_testDataDir, "all-key-variants.json"))],
            prefix: "DOTNET_",
            includePattern: "^DOTNET_StringArray__");
        var content = GenerateAndRead(options);

        Assert.Contains("DOTNET_StringArray__0=\"Apple\"", content);
        Assert.Contains("DOTNET_StringArray__1=\"Banana\"", content);
        Assert.Contains("DOTNET_StringArray__2=\"Cherry\"", content);
    }

    [Fact]
    public void Generate_ArrayKeys_Tokenized()
    {
        var options = CreateOptions(
            inputFiles: [new FileInfo(Path.Combine(_testDataDir, "all-key-variants.json"))],
            tokenize: true,
            includePattern: "^Endpoints__0");
        var content = GenerateAndRead(options);

        Assert.Contains("Endpoints__0__Name=\"$(Endpoints__0__Name)\"", content);
        Assert.Contains("Endpoints__0__Url=\"$(Endpoints__0__Url)\"", content);
        Assert.Contains("Endpoints__0__Port=\"$(Endpoints__0__Port)\"", content);
    }

    [Fact]
    public void Generate_ConnectionStringsWithSpecialChars_PreservesValues()
    {
        var options = CreateOptions(
            inputFiles: [new FileInfo(Path.Combine(_testDataDir, "all-key-variants.json"))],
            includePattern: "^ConnectionStrings__");
        var content = GenerateAndRead(options);

        Assert.Contains("ConnectionStrings__DefaultConnection=\"Server=myserver;Database=mydb;User Id=sa;Password=secret;\"", content);
        Assert.Contains("ConnectionStrings__Redis=\"redis.example.com:6379,abortConnect=false\"", content);
    }

    [Fact]
    public void Generate_ColonInKeyName_NormalizesToSeparator()
    {
        var options = CreateOptions(
            inputFiles: [new FileInfo(Path.Combine(_testDataDir, "all-key-variants.json"))],
            includePattern: "^KeyWith__Colon");
        var content = GenerateAndRead(options);

        // Colons in key names are normalized to the separator
        Assert.Contains("KeyWith__Colon=\"colon-value\"", content);
    }

    #endregion
}
