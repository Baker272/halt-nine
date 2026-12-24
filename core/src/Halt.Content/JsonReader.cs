#nullable enable
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Halt.Content
{
    /// <summary>
    /// Reads strict JSON with whole numbers only. A decimal point in content is an error,
    /// because rules never use floating point.
    /// </summary>
    internal sealed class JsonReader
    {
        private const int MaxDepth = 32;

        private readonly string _text;
        private int _position;
        private int _line = 1;

        private JsonReader(string text)
        {
            _text = text;
        }

        /// <exception cref="JsonException">The text is not valid.</exception>
        public static JsonValue Parse(string text)
        {
            var reader = new JsonReader(text);
            JsonValue value = reader.ReadValue(0);
            reader.SkipSpace();
            if (reader._position != text.Length)
            {
                throw reader.Error("There is extra text after the end.");
            }

            return value;
        }

        private JsonValue ReadValue(int depth)
        {
            if (depth > MaxDepth)
            {
                throw Error("The file is nested too deeply.");
            }

            SkipSpace();
            char next = Peek();
            switch (next)
            {
                case '{':
                    return ReadObject(depth);
                case '[':
                    return ReadList(depth);
                case '"':
                    int line = _line;
                    return new JsonValue(JsonKind.Text, line) { Text = ReadText() };
                case 't':
                    ReadWord("true");
                    return new JsonValue(JsonKind.Boolean, _line) { Boolean = true };
                case 'f':
                    ReadWord("false");
                    return new JsonValue(JsonKind.Boolean, _line);
                case 'n':
                    ReadWord("null");
                    return new JsonValue(JsonKind.Null, _line);
                default:
                    return ReadNumber();
            }
        }

        private JsonValue ReadObject(int depth)
        {
            var result = new JsonValue(JsonKind.Object, _line);
            var seen = new HashSet<string>();
            _position++;
            SkipSpace();
            if (Peek() == '}')
            {
                _position++;
                return result;
            }

            while (true)
            {
                SkipSpace();
                if (Peek() != '"')
                {
                    throw Error("Expected a name in quotes.");
                }

                string name = ReadText();
                if (!seen.Add(name))
                {
                    throw Error("\"" + name + "\" appears twice.");
                }

                SkipSpace();
                Expect(':');
                result.Members.Add(new KeyValuePair<string, JsonValue>(name, ReadValue(depth + 1)));
                SkipSpace();
                if (Peek() == ',')
                {
                    _position++;
                    continue;
                }

                Expect('}');
                return result;
            }
        }

        private JsonValue ReadList(int depth)
        {
            var result = new JsonValue(JsonKind.List, _line);
            _position++;
            SkipSpace();
            if (Peek() == ']')
            {
                _position++;
                return result;
            }

            while (true)
            {
                result.Items.Add(ReadValue(depth + 1));
                SkipSpace();
                if (Peek() == ',')
                {
                    _position++;
                    continue;
                }

                Expect(']');
                return result;
            }
        }

        private JsonValue ReadNumber()
        {
            int start = _position;
            if (Peek() == '-')
            {
                _position++;
            }

            int digits = _position;
            while (Peek() >= '0' && Peek() <= '9')
            {
                _position++;
            }

            if (_position == digits)
            {
                throw Error("Expected a value.");
            }

            if (_text[digits] == '0' && _position - digits > 1)
            {
                throw Error("Numbers cannot start with 0.");
            }

            if (Peek() == '.' || Peek() == 'e' || Peek() == 'E')
            {
                throw Error("Only whole numbers are allowed. Store fractions in thousandths.");
            }

            string text = _text.Substring(start, _position - start);
            if (!long.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long number))
            {
                throw Error("The number is too large.");
            }

            return new JsonValue(JsonKind.Number, _line) { Number = number };
        }

        private string ReadText()
        {
            Expect('"');
            var result = new StringBuilder();
            while (true)
            {
                char next = Peek();
                if (next == '\0' || next == '\n')
                {
                    throw Error("A text is missing its closing quote.");
                }

                _position++;
                if (next == '"')
                {
                    return result.ToString();
                }

                if (next < ' ')
                {
                    throw Error("Control characters must be escaped.");
                }

                result.Append(next == '\\' ? ReadEscape() : next);
            }
        }

        private char ReadEscape()
        {
            char code = Peek();
            _position++;
            switch (code)
            {
                case '"':
                case '\\':
                case '/':
                    return code;
                case 'n':
                    return '\n';
                case 't':
                    return '\t';
                case 'r':
                    return '\r';
                case 'b':
                    return '\b';
                case 'f':
                    return '\f';
                case 'u':
                    if (_position + 4 <= _text.Length &&
                        ushort.TryParse(_text.Substring(_position, 4), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out ushort unit))
                    {
                        _position += 4;
                        return (char)unit;
                    }

                    throw Error("A \\u escape needs four hex digits.");
                default:
                    throw Error("Unknown escape.");
            }
        }

        private void ReadWord(string word)
        {
            if (string.CompareOrdinal(_text, _position, word, 0, word.Length) != 0)
            {
                throw Error("Expected a value.");
            }

            _position += word.Length;
        }

        private void Expect(char wanted)
        {
            if (Peek() != wanted)
            {
                throw Error("Expected '" + wanted + "'.");
            }

            _position++;
        }

        private char Peek() => _position < _text.Length ? _text[_position] : '\0';

        private void SkipSpace()
        {
            while (_position < _text.Length)
            {
                char next = _text[_position];
                if (next == '\n')
                {
                    _line++;
                }
                else if (next != ' ' && next != '\t' && next != '\r')
                {
                    return;
                }

                _position++;
            }
        }

        private JsonException Error(string message) => new JsonException(_line, message);
    }
}
