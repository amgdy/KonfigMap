namespace KonfigMap.Options;

internal struct PropsGenDefaults
{
    public const string OutputDirectory = ".";

    public const string OutputFilename = "env.properties";

    public const string Separator = "__";

    public const string Prefix = "";

    public const bool ShouldTokenize = false;

    public const string TokenPrefix = "$(";

    public const string TokenSuffix = ")";

    public const string ExcludePattern = "";

    public const string IncludePattern = "";

    public const bool LeafOnly = true;

    public const bool SortKeys = false;

    public const bool DryRun = false;

    public const int RegexTimeoutMilliseconds = 500;
}
