namespace KonfigMap.Options;

internal class GenerateOptions
{
    public string InputPath { get; set; }

    public string OutputPath { get; set; }

    public string Delimiter { get; set; } = "__";

    public bool Tokenize { get; set; }

    public string TokenPrefix { get; set; } = "#{";


    public string TokenSuffix { get; set; } = "}#";
}
