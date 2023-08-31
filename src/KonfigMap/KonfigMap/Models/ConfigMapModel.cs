using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace KonfigMap.Models;

internal class ConfigMapModel
{
    public string ApiVersion { get; set; } = "v1";

    public string Kind { get; set; } = "ConfigMap";

    public Metadata Metadata { get; set; } = new Metadata("myconfigmap")
    {
        Labels = new Dictionary<string, string>
        {
            { "name", "myconfig" },
            { "environment" , "production" }
        }
    };

    public Dictionary<string, string> Data { get; set; } = new Dictionary<string, string>();

    public string ToYaml()
    {
        var serializer = new SerializerBuilder().WithNamingConvention(CamelCaseNamingConvention.Instance).Build();
        var yaml = serializer.Serialize(this);

        return yaml;
    }

}