using System.CommandLine.Invocation;

namespace KonfigMap.Options
{
    internal struct PropsGenDefaults
    {
        public const string OutputDirectory = ".";

        public const string OutputFilename = "env.properties";

        public const string EnvironmentVariableDelimiter = "__";

        public const string EnvironmentVariablePrefix = "";

        public const bool ShouldTokenize = false;

        public const string TokenPrefix = "$(";

        public const string TokenSuffix = ")";
    }

    internal class PropsGenOptions
    {
        public List<FileInfo> ConfigFiles { get; set; } = new List<FileInfo>();

        public List<DirectoryInfo> ConfigDirectories { get; set; } = new List<DirectoryInfo>();

        public DirectoryInfo OutputDirectory { get; set; } = new DirectoryInfo(PropsGenDefaults.OutputDirectory);

        public string OutputFilename { get; set; } = PropsGenDefaults.OutputFilename;

        public string EnvironmentVariableDelimiter { get; set; } = PropsGenDefaults.EnvironmentVariableDelimiter;

        public string EnvironmentVariablePrefix { get; set; } = PropsGenDefaults.EnvironmentVariablePrefix;

        public bool ShouldTokenize { get; set; } = PropsGenDefaults.ShouldTokenize;

        public string TokenPrefix { get; set; } = PropsGenDefaults.TokenPrefix;

        public string TokenSuffix { get; set; } = PropsGenDefaults.TokenSuffix;
    }
}
