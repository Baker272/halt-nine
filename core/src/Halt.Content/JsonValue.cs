#nullable enable
using System.Collections.Generic;

namespace Halt.Content
{
    internal enum JsonKind
    {
        Null,
        Boolean,
        Number,
        Text,
        List,
        Object,
    }

    /// <summary>One value from a JSON file, with the line it came from for error messages.</summary>
    internal sealed class JsonValue
    {
        public JsonValue(JsonKind kind, int line)
        {
            Kind = kind;
            Line = line;
        }

        public JsonKind Kind { get; }

        public int Line { get; }

        public bool Boolean { get; set; }

        public long Number { get; set; }

        public string Text { get; set; } = "";

        public List<JsonValue> Items { get; } = new List<JsonValue>();

        /// <summary>Kept in file order.</summary>
        public List<KeyValuePair<string, JsonValue>> Members { get; } = new List<KeyValuePair<string, JsonValue>>();
    }
}
