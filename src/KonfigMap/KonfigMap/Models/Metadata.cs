// Ignore Spelling: Metadata

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace KonfigMap.Models
{
    internal class Metadata
    {
        public Metadata(string name)
        {
            Name = name;
        }
        public string Name { get; set; }

        public Dictionary<string, string> Labels { get; set; } = new Dictionary<string, string>();
    }
}
