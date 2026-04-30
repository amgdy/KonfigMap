namespace KonfigMap.Options;

internal class PropsGenOptions
{
    public List<FileInfo> ConfigFiles { get; set; } = [];

    public List<DirectoryInfo> ConfigDirectories { get; set; } = [];

    public DirectoryInfo OutputDirectory { get; set; } = new(PropsGenDefaults.OutputDirectory);

    public string OutputFilename { get; set; } = PropsGenDefaults.OutputFilename;

    public string EnvironmentVariableDelimiter { get; set; } = PropsGenDefaults.EnvironmentVariableDelimiter;

    public string EnvironmentVariablePrefix { get; set; } = PropsGenDefaults.EnvironmentVariablePrefix;

    public bool ShouldTokenize { get; set; } = PropsGenDefaults.ShouldTokenize;

    public string TokenPrefix { get; set; } = PropsGenDefaults.TokenPrefix;

    public string TokenSuffix { get; set; } = PropsGenDefaults.TokenSuffix;

    public string KeyExclusionRegex { get; set; } = PropsGenDefaults.KeyExclusionRegex;
}
