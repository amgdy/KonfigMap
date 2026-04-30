namespace KonfigMap.Options;

internal class PropsGenOptions
{
    public List<FileInfo> InputFiles { get; set; } = [];

    public List<DirectoryInfo> InputDirectories { get; set; } = [];

    public DirectoryInfo OutputDirectory { get; set; } = new(PropsGenDefaults.OutputDirectory);

    public string OutputFilename { get; set; } = PropsGenDefaults.OutputFilename;

    public string Separator { get; set; } = PropsGenDefaults.Separator;

    public string Prefix { get; set; } = PropsGenDefaults.Prefix;

    public bool ShouldTokenize { get; set; } = PropsGenDefaults.ShouldTokenize;

    public string TokenPrefix { get; set; } = PropsGenDefaults.TokenPrefix;

    public string TokenSuffix { get; set; } = PropsGenDefaults.TokenSuffix;

    public string ExcludePattern { get; set; } = PropsGenDefaults.ExcludePattern;

    public string IncludePattern { get; set; } = PropsGenDefaults.IncludePattern;

    public bool LeafOnly { get; set; } = PropsGenDefaults.LeafOnly;

    public bool SortKeys { get; set; } = PropsGenDefaults.SortKeys;

    public bool DryRun { get; set; } = PropsGenDefaults.DryRun;
}
