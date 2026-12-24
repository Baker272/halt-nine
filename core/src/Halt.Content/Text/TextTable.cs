#nullable enable
using System;
using System.Collections.Generic;
using System.Text;

namespace Halt.Content
{
    /// <summary>All templates by key.</summary>
    internal sealed class TextTable
    {
        private readonly Dictionary<string, Template> _templates = new Dictionary<string, Template>();

        public TextTable(IReadOnlyDictionary<string, string> strings)
        {
            foreach (KeyValuePair<string, string> entry in strings)
            {
                _templates.Add(entry.Key, Template.TryParse(entry.Value) ?? throw new ArgumentException("The braces in \"" + entry.Key + "\" do not work out."));
            }
        }

        public bool Has(string key) => _templates.ContainsKey(key);

        /// <exception cref="KeyNotFoundException">Nobody wrote this text. A test looks for every one of them.</exception>
        public TextLine Line(string key, params Slot[] slots) =>
            _templates.TryGetValue(key, out Template? template)
                ? template.Fill(key, slots)
                : throw new KeyNotFoundException("There is no text \"" + key + "\" in content/strings.");

        public string Text(string key, params Slot[] slots) => Line(key, slots).ToString();

        /// <summary>
        /// The form of a text for a number: key.zero when it exists, key.one or key.many. A language with
        /// more forms gets them here.
        /// </summary>
        public string FormFor(string key, long number)
        {
            if (number == 0 && Has(key + ".zero"))
            {
                return key + ".zero";
            }

            return key + (number == 1 ? ".one" : ".many");
        }

        /// <summary>The name of an enum value as keys spell it: TransitCard becomes transit_card.</summary>
        public static string KeyOf(Enum value)
        {
            var key = new StringBuilder();
            foreach (char c in value.ToString())
            {
                if (char.IsUpper(c) && key.Length > 0)
                {
                    key.Append('_');
                }

                key.Append(char.ToLowerInvariant(c));
            }

            return key.ToString();
        }
    }
}
