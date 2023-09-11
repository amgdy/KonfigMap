// Ignore Spelling: Metadata

namespace KonfigMap.Models
{
    internal class Metadata
    {

        public string Name { get; set; }

        public Dictionary<string, string> Labels { get; set; } = new Dictionary<string, string>();
    }
}
