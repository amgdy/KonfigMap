using KonfigMap.Commands;
using KonfigMap.Options;
using Microsoft.Extensions.Logging.Abstractions;

namespace KonfigMap.Tests;

public class PropertiesGeneratorTests
{
    private readonly string _testDataDir;
    private readonly string _outputDir;

    public PropertiesGeneratorTests()
    {
        _testDataDir = Path.Combine(AppContext.BaseDirectory, "TestData");
        _outputDir = Path.Combine(Path.GetTempPath(), "KonfigMapTests", Guid.NewGuid().ToString());
        Directory.CreateDirectory(_outputDir);
    }

    [Fact]
    public void Generate_FromConfigDir_ProducesPropertiesFile()
    {
        var command = new PropertiesGeneratorCommand(NullLogger<PropertiesGeneratorCommand>.Instance);

        var options = new PropsGenOptions
        {
            ConfigDirectories = new List<DirectoryInfo> { new DirectoryInfo(_testDataDir) },
            ConfigFiles = new List<FileInfo>(),
            OutputDirectory = new DirectoryInfo(_outputDir),
            OutputFilename = "test.properties",
            EnvironmentVariableDelimiter = "__",
            EnvironmentVariablePrefix = "",
            ShouldTokenize = false,
            TokenPrefix = "$(",
            TokenSuffix = ")",
            KeyExclusionRegex = ""
        };

        InvokeGenerate(command, options);

        var outputFile = Path.Combine(_outputDir, "test.properties");
        Assert.True(File.Exists(outputFile));

        var content = File.ReadAllText(outputFile);
        Assert.Contains("ConnectionStrings__DefaultConnection=Server=localhost;Database=mydb", content);
        Assert.Contains("Logging__LogLevel__Default=Information", content);
        Assert.Contains("AppSettings__ApiUrl=https://api.example.com", content);
        Assert.Contains("Feature__Enabled=true", content);
    }

    [Fact]
    public void Generate_FromConfigFile_ProducesPropertiesFile()
    {
        var command = new PropertiesGeneratorCommand(NullLogger<PropertiesGeneratorCommand>.Instance);

        var options = new PropsGenOptions
        {
            ConfigDirectories = new List<DirectoryInfo>(),
            ConfigFiles = new List<FileInfo> { new FileInfo(Path.Combine(_testDataDir, "appsettings.json")) },
            OutputDirectory = new DirectoryInfo(_outputDir),
            OutputFilename = "test.properties",
            EnvironmentVariableDelimiter = "__",
            EnvironmentVariablePrefix = "",
            ShouldTokenize = false,
            TokenPrefix = "$(",
            TokenSuffix = ")",
            KeyExclusionRegex = ""
        };

        InvokeGenerate(command, options);

        var outputFile = Path.Combine(_outputDir, "test.properties");
        Assert.True(File.Exists(outputFile));

        var content = File.ReadAllText(outputFile);
        Assert.Contains("ConnectionStrings__DefaultConnection=Server=localhost;Database=mydb", content);
        Assert.DoesNotContain("Feature__Enabled", content);
    }

    [Fact]
    public void Generate_WithPrefix_AddsPrefix()
    {
        var command = new PropertiesGeneratorCommand(NullLogger<PropertiesGeneratorCommand>.Instance);

        var options = new PropsGenOptions
        {
            ConfigDirectories = new List<DirectoryInfo>(),
            ConfigFiles = new List<FileInfo> { new FileInfo(Path.Combine(_testDataDir, "additional.json")) },
            OutputDirectory = new DirectoryInfo(_outputDir),
            OutputFilename = "test.properties",
            EnvironmentVariableDelimiter = "__",
            EnvironmentVariablePrefix = "DOTNET_",
            ShouldTokenize = false,
            TokenPrefix = "$(",
            TokenSuffix = ")",
            KeyExclusionRegex = ""
        };

        InvokeGenerate(command, options);

        var outputFile = Path.Combine(_outputDir, "test.properties");
        var content = File.ReadAllText(outputFile);
        Assert.Contains("DOTNET_Feature__Enabled=true", content);
        Assert.Contains("DOTNET_Feature__Name=TestFeature", content);
    }

    [Fact]
    public void Generate_WithTokenize_ProducesTokenValues()
    {
        var command = new PropertiesGeneratorCommand(NullLogger<PropertiesGeneratorCommand>.Instance);

        var options = new PropsGenOptions
        {
            ConfigDirectories = new List<DirectoryInfo>(),
            ConfigFiles = new List<FileInfo> { new FileInfo(Path.Combine(_testDataDir, "additional.json")) },
            OutputDirectory = new DirectoryInfo(_outputDir),
            OutputFilename = "test.properties",
            EnvironmentVariableDelimiter = "__",
            EnvironmentVariablePrefix = "",
            ShouldTokenize = true,
            TokenPrefix = "$(",
            TokenSuffix = ")",
            KeyExclusionRegex = ""
        };

        InvokeGenerate(command, options);

        var outputFile = Path.Combine(_outputDir, "test.properties");
        var content = File.ReadAllText(outputFile);
        Assert.Contains("Feature__Enabled=$(Feature__Enabled)", content);
        Assert.Contains("Feature__Name=$(Feature__Name)", content);
    }

    [Fact]
    public void Generate_WithKeyExclusion_ExcludesMatchedKeys()
    {
        var command = new PropertiesGeneratorCommand(NullLogger<PropertiesGeneratorCommand>.Instance);

        var options = new PropsGenOptions
        {
            ConfigDirectories = new List<DirectoryInfo>(),
            ConfigFiles = new List<FileInfo> { new FileInfo(Path.Combine(_testDataDir, "appsettings.json")) },
            OutputDirectory = new DirectoryInfo(_outputDir),
            OutputFilename = "test.properties",
            EnvironmentVariableDelimiter = "__",
            EnvironmentVariablePrefix = "",
            ShouldTokenize = false,
            TokenPrefix = "$(",
            TokenSuffix = ")",
            KeyExclusionRegex = "Logging.*"
        };

        InvokeGenerate(command, options);

        var outputFile = Path.Combine(_outputDir, "test.properties");
        var content = File.ReadAllText(outputFile);
        Assert.DoesNotContain("Logging", content);
        Assert.Contains("ConnectionStrings__DefaultConnection", content);
    }

    [Fact]
    public void Generate_WithCustomDelimiter_UsesDelimiter()
    {
        var command = new PropertiesGeneratorCommand(NullLogger<PropertiesGeneratorCommand>.Instance);

        var options = new PropsGenOptions
        {
            ConfigDirectories = new List<DirectoryInfo>(),
            ConfigFiles = new List<FileInfo> { new FileInfo(Path.Combine(_testDataDir, "additional.json")) },
            OutputDirectory = new DirectoryInfo(_outputDir),
            OutputFilename = "test.properties",
            EnvironmentVariableDelimiter = ".",
            EnvironmentVariablePrefix = "",
            ShouldTokenize = false,
            TokenPrefix = "$(",
            TokenSuffix = ")",
            KeyExclusionRegex = ""
        };

        InvokeGenerate(command, options);

        var outputFile = Path.Combine(_outputDir, "test.properties");
        var content = File.ReadAllText(outputFile);
        Assert.Contains("Feature.Enabled=true", content);
    }

    private static void InvokeGenerate(PropertiesGeneratorCommand command, PropsGenOptions options)
    {
        // Use reflection to invoke the private Generate method for testing
        var method = typeof(PropertiesGeneratorCommand).GetMethod("Generate",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        method!.Invoke(command, new object[] { options });
    }
}
