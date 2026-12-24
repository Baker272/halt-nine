#nullable enable
using System;
using System.Collections.Generic;
using System.Text;

namespace Halt.Content
{
    /// <summary>
    /// A whole sentence with slots, such as "I am going to {place}." A slot that is written with a
    /// capital, such as {Place}, starts its value with a capital too.
    /// </summary>
    internal sealed class Template
    {
        private readonly List<(string Text, bool IsSlot)> _pieces;

        private Template(List<(string Text, bool IsSlot)> pieces)
        {
            _pieces = pieces;
        }

        /// <summary>Null when the braces do not work out.</summary>
        public static Template? TryParse(string text)
        {
            var pieces = new List<(string, bool)>();
            var piece = new StringBuilder();
            bool isSlot = false;
            foreach (char c in text)
            {
                if (c == (isSlot ? '}' : '{'))
                {
                    if (isSlot && piece.Length == 0)
                    {
                        return null;
                    }

                    if (piece.Length > 0)
                    {
                        pieces.Add((piece.ToString(), isSlot));
                    }

                    piece.Clear();
                    isSlot = !isSlot;
                    continue;
                }

                if (c == '{' || c == '}' || (isSlot && !IsNamePart(c, piece.Length == 0)))
                {
                    return null;
                }

                piece.Append(c);
            }

            if (isSlot)
            {
                return null;
            }

            if (piece.Length > 0)
            {
                pieces.Add((piece.ToString(), false));
            }

            return new Template(pieces);
        }

        /// <param name="key">For the error message.</param>
        /// <exception cref="InvalidOperationException">The text asks for something that this line does not have.</exception>
        public TextLine Fill(string key, params Slot[] slots)
        {
            var parts = new List<TextPart>();
            foreach ((string text, bool isSlot) in _pieces)
            {
                parts.Add(isSlot ? FillOne(key, text, slots) : new TextPart(text));
            }

            return new TextLine(parts);
        }

        public static string Capitalised(string text) =>
            text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text.Substring(1);

        private static TextPart FillOne(string key, string name, Slot[] slots)
        {
            string wanted = char.ToLowerInvariant(name[0]) + name.Substring(1);
            foreach (Slot slot in slots)
            {
                if (slot.Name == wanted)
                {
                    return new TextPart(name == wanted ? slot.Text : Capitalised(slot.Text), slot.Fact);
                }
            }

            throw new InvalidOperationException("The text \"" + key + "\" has the slot {" + name + "}, and nothing fills it.");
        }

        private static bool IsNamePart(char c, bool isFirst) => (c >= 'a' && c <= 'z') || (isFirst ? c >= 'A' && c <= 'Z' : c == '_');
    }
}
