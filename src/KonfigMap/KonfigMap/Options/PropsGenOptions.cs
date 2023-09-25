namespace KonfigMap.Options;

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

    public string KeyExclusionRegex { get; set; } = PropsGenDefaults.KeyExclusionRegex;
}
