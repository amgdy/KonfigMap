using KonfigMap.Extensions;
using KonfigMap.Models;
using KonfigMap.Options;
using Newtonsoft.Json.Linq;
using System.CommandLine;
using System.Text.RegularExpressions;

namespace KonfigMap.Commands
{
    internal class ConfigMapGeneratorService : IAppCommand
    {

        public ConfigMapGeneratorService()
        {


            var generateCommand = new Command("generate", "Generates ConfigMap out of ASP.NET Core json config files.");
            generateCommand.IsHidden = true;

            var inputOption = new Option<string>(new[] { "--input", "-i" }, "Path to folder which contains all of the json files.")
            {
                IsRequired = true
            };
            var delimiterOption = new Option<string>(new[] { "--delimiter", "-d" }, getDefaultValue: () => "__", "Environment variable delimiter.");
            var outputOption = new Option<string>(new[] { "--output", "-o" }, "Path to folder to store the generated ConfigMap files.")
            {
                IsRequired = true
            };

            var tokenizeOption = new Option<bool>(new[] { "--tokenize", "-t" }, getDefaultValue: () => false, "Generate a tokenized ConfigMap files");
            var tokenPrefixOption = new Option<string>(new[] { "--token-prefix", "-tp" }, getDefaultValue: () => "#{", "Token Prefix");
            var tokenSuffixOption = new Option<string>(new[] { "--token-suffix", "-ts" }, getDefaultValue: () => "}#", "Token Suffix");

            var configFilesOption = new Option<string[]>(new[] { "--config-file", "-cf" }, "Config Files");

            generateCommand.AddOption(inputOption);
            generateCommand.AddOption(outputOption);
            generateCommand.AddOption(delimiterOption);
            generateCommand.AddOption(tokenizeOption);
            generateCommand.AddOption(tokenPrefixOption);
            generateCommand.AddOption(tokenSuffixOption);
            generateCommand.AddOption(configFilesOption);
            generateCommand.SetHandler((input, output, delimiter, tokenize, tokenPrefix, tokenSuffix, configFiles) =>
            {
                foreach (var configFile in configFiles)
                {
                    Console.WriteLine(configFile);
                }
                var generateOptions = new GenerateOptions
                {
                    InputPath = input,
                    OutputPath = output,
                    Delimiter = delimiter,
                    Tokenize = tokenize,
                    TokenPrefix = tokenPrefix,
                    TokenSuffix = tokenSuffix
                };

                //var service = new ConfigMapGeneratorService(generateOptions);

                Start(generateOptions);


            }, inputOption, outputOption, delimiterOption, tokenizeOption, tokenPrefixOption, tokenSuffixOption, configFilesOption);


            Command = generateCommand;
        }

        public Command Command { get; set; }

        public void Start(GenerateOptions generateOptions)
        {
            var jsonFiles = Directory.GetFiles(generateOptions.InputPath, "*.json", SearchOption.AllDirectories);

            foreach (var jsonFile in jsonFiles)
            {
                Console.WriteLine(jsonFile);

                var jsonText = File.ReadAllText(jsonFile);

                var jsonObject = JObject.Parse(jsonText);

                var data = GenerateData(0, jsonObject.AsJEnumerable(), generateOptions);

                foreach (var item in data)
                {
                    Console.WriteLine($"{item.Key} = {item.Value}");
                }

                var configMapModel = new ConfigMapModel("myconfigmapfile")
                {
                    Data = data
                };

                var yaml = configMapModel.ToYaml();

                Console.WriteLine(yaml);
            }
        }

        internal Dictionary<string, string> GenerateData(int level, IJEnumerable<JToken> tokens, GenerateOptions generateOptions)
        {
            var data = new Dictionary<string, string>();

            if (tokens != null)
            {
                foreach (var token in tokens)
                {
                    var path = token.Path;

                    string pattern = @"\[(?<index>\d)\]\.?";
                    string substitution = @$"{generateOptions.Delimiter}${{index}}{generateOptions.Delimiter}";
                    path = Regex.Replace(path, pattern, substitution);
                    path = path.Replace(".", generateOptions.Delimiter);

                    switch (token.Type)
                    {
                        case JTokenType.Property:

                            {
                                var property = (JProperty)token;

                                switch (property.Value.Type)
                                {
                                    case JTokenType.Array:
                                        if (property.Value.First?.Type == JTokenType.Object)
                                        {
                                            data.AddRange(GenerateData(level + 1, property.Value.AsJEnumerable(), generateOptions));
                                        }
                                        else
                                        {
                                            data.Add(path, GetValue(path, property.Value, generateOptions));
                                        }
                                        break;
                                    case JTokenType.Object:
                                        GenerateData(level + 1, property.Value.AsJEnumerable(),  generateOptions);
                                        break;
                                    default:
                                        data.Add(path, GetValue(path, property.Value, generateOptions));
                                        break;
                                }
                            }
                            break;
                        case JTokenType.Object:
                            {
                                var obj = (JObject)token;
                                data.AddRange(GenerateData(level + 1, obj.AsJEnumerable(), generateOptions));
                            }
                            break;
                        default:
                            data.Add(path, GetValue(path, token, generateOptions));
                            break;
                    }
                }
            }

            return data;
        }

        private string GetValue(string name, JToken token, GenerateOptions generateOptions)
        {
            if (generateOptions.Tokenize)
            {
                return $"{generateOptions.TokenPrefix}{name}{generateOptions.TokenSuffix}";
            }

            return token.ToString(Newtonsoft.Json.Formatting.None);
        }
    }
}
