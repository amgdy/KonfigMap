namespace KonfigMap.Options;

internal struct PropsGenDefaults
{
    public const string OutputDirectory = ".";

    public const string OutputFilename = "env.properties";

    public const string EnvironmentVariableDelimiter = "__";

    public const string EnvironmentVariablePrefix = "";

    public const bool ShouldTokenize = false;

    public const string TokenPrefix = "$(";

    public const string TokenSuffix = ")";

    public const string KeyExclusionRegex = "";
}
