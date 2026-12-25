#nullable enable
using System;
using System.Collections.Generic;
using Halt.Core.Desk;

namespace Halt.Content
{
    /// <summary>
    /// Reads the fields of one JSON object and reports every problem instead of stopping at the
    /// first. Call <see cref="Finish"/> last, so that misspelled field names are caught.
    /// </summary>
    internal sealed class ObjectReader
    {
        private readonly JsonValue _source;
        private readonly string _file;
        private readonly List<string> _problems;
        private readonly HashSet<string> _used = new HashSet<string>();

        public ObjectReader(JsonValue source, string file, List<string> problems)
        {
            _source = source;
            _file = file;
            _problems = problems;
            if (source.Kind != JsonKind.Object)
            {
                Report(source.Line, "Expected an object in braces.");
            }
        }

        public string Text(string name)
        {
            JsonValue? value = Find(name, JsonKind.Text, required: true);
            if (value != null && value.Text.Trim().Length == 0)
            {
                Report(value.Line, "\"" + name + "\" is empty.");
            }

            return value?.Text ?? "";
        }

        public string? OptionalText(string name) => Find(name, JsonKind.Text, required: false)?.Text;

        public int Number(string name, int min, int max)
        {
            JsonValue? value = Find(name, JsonKind.Number, required: true);
            return value == null ? min : InRange(value, "\"" + name + "\"", min, max);
        }

        public bool Boolean(string name) => Find(name, JsonKind.Boolean, required: true)?.Boolean ?? false;

        public string Choice(string name, params string[] choices)
        {
            JsonValue? value = Find(name, JsonKind.Text, required: true);
            return value == null ? choices[0] : CheckChoice(value, name, choices);
        }

        public string? OptionalChoice(string name, params string[] choices)
        {
            JsonValue? value = Find(name, JsonKind.Text, required: false);
            return value == null ? null : CheckChoice(value, name, choices);
        }

        public IReadOnlyList<int> Numbers(string name, int count, int min, int max)
        {
            var result = new int[count];
            JsonValue? value = Find(name, JsonKind.List, required: true);
            if (value != null && value.Items.Count != count)
            {
                Report(value.Line, "\"" + name + "\" needs exactly " + count + " numbers.");
                value = null;
            }

            for (int i = 0; i < count; i++)
            {
                result[i] = min;
                if (value == null)
                {
                    continue;
                }

                if (value.Items[i].Kind != JsonKind.Number)
                {
                    Report(value.Items[i].Line, "\"" + name + "\" may only hold numbers.");
                    continue;
                }

                result[i] = InRange(value.Items[i], "\"" + name + "\"", min, max);
            }

            return result;
        }

        /// <summary>A pair of numbers, low then high.</summary>
        public NumberRange Range(string name, int min, int max)
        {
            IReadOnlyList<int> ends = Numbers(name, 2, min, max);
            if (ends[1] >= ends[0])
            {
                return new NumberRange(ends[0], ends[1]);
            }

            Report("\"" + name + "\" must go from low to high.");
            return new NumberRange(ends[0], ends[0]);
        }

        /// <summary>The texts in a list that must not be empty.</summary>
        public IReadOnlyList<string> Texts(string name)
        {
            var result = new List<string>();
            JsonValue? value = Find(name, JsonKind.List, required: true);
            if (value != null)
            {
                foreach (JsonValue item in value.Items)
                {
                    if (item.Kind != JsonKind.Text || item.Text.Trim().Length == 0)
                    {
                        Report(item.Line, "\"" + name + "\" may only hold texts that are not empty.");
                        continue;
                    }

                    result.Add(item.Text);
                }

                if (value.Items.Count == 0)
                {
                    Report(value.Line, "\"" + name + "\" needs at least one entry.");
                }
            }

            return result;
        }

        /// <summary>Numbers by name, such as {"hat.felt_hat": 60}. Empty when the field is missing.</summary>
        public IReadOnlyDictionary<string, int> OptionalNumbersByName(string name, int min, int max)
        {
            var result = new Dictionary<string, int>();
            JsonValue? value = Find(name, JsonKind.Object, required: false);
            if (value != null)
            {
                foreach (KeyValuePair<string, JsonValue> member in value.Members)
                {
                    if (member.Value.Kind != JsonKind.Number)
                    {
                        Report(member.Value.Line, "\"" + member.Key + "\" must be a number.");
                        continue;
                    }

                    result[member.Key] = InRange(member.Value, "\"" + member.Key + "\"", min, max);
                }
            }

            return result;
        }

        /// <summary>An object inside this one.</summary>
        public ObjectReader Object(string name) =>
            new ObjectReader(Find(name, JsonKind.Object, required: true) ?? new JsonValue(JsonKind.Object, _source.Line), _file, _problems);

        /// <summary>The objects in a list that must not be empty.</summary>
        public IReadOnlyList<ObjectReader> Objects(string name)
        {
            IReadOnlyList<ObjectReader> result = PossiblyNoObjects(name);
            if (result.Count == 0)
            {
                Report("\"" + name + "\" needs at least one entry.");
            }

            return result;
        }

        /// <summary>The objects in a list that must be there but may be empty.</summary>
        public IReadOnlyList<ObjectReader> PossiblyNoObjects(string name)
        {
            var result = new List<ObjectReader>();
            JsonValue? value = Find(name, JsonKind.List, required: true);
            if (value != null)
            {
                foreach (JsonValue item in value.Items)
                {
                    result.Add(new ObjectReader(item, _file, _problems));
                }
            }

            return result;
        }

        public ObjectReader? OptionalObject(string name)
        {
            JsonValue? value = Find(name, JsonKind.Object, required: false);
            return value == null ? null : new ObjectReader(value, _file, _problems);
        }

        public bool Has(string name)
        {
            foreach (KeyValuePair<string, JsonValue> member in _source.Members)
            {
                if (member.Key == name)
                {
                    return true;
                }
            }

            return false;
        }

        public void Finish()
        {
            foreach (KeyValuePair<string, JsonValue> member in _source.Members)
            {
                if (!_used.Contains(member.Key))
                {
                    Report(member.Value.Line, "Unknown field \"" + member.Key + "\".");
                }
            }
        }

        public void Report(string message) => Report(_source.Line, message);

        /// <summary>Reports a problem with another file that this one depends on.</summary>
        public void ReportFile(string file, string message) => _problems.Add(file + ":1: " + message);

        private JsonValue? Find(string name, JsonKind kind, bool required)
        {
            _used.Add(name);
            foreach (KeyValuePair<string, JsonValue> member in _source.Members)
            {
                if (member.Key != name)
                {
                    continue;
                }

                if (member.Value.Kind == JsonKind.Null && !required)
                {
                    return null;
                }

                if (member.Value.Kind != kind)
                {
                    Report(member.Value.Line, "\"" + name + "\" has the wrong type.");
                    return null;
                }

                return member.Value;
            }

            if (required && _source.Kind == JsonKind.Object)
            {
                Report(_source.Line, "\"" + name + "\" is missing.");
            }

            return null;
        }

        private int InRange(JsonValue value, string label, int min, int max)
        {
            if (value.Number >= min && value.Number <= max)
            {
                return (int)value.Number;
            }

            Report(value.Line, label + " must be from " + min + " to " + max + ".");
            return min;
        }

        private string CheckChoice(JsonValue value, string name, string[] choices)
        {
            if (Array.IndexOf(choices, value.Text) >= 0)
            {
                return value.Text;
            }

            Report(value.Line, "\"" + name + "\" must be one of: " + string.Join(", ", choices) + ".");
            return choices[0];
        }

        private void Report(int line, string message) => _problems.Add(_file + ":" + line + ": " + message);
    }
}
