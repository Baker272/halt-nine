#nullable enable
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Halt.Content;
using Halt.Core.Desk.Facts;

namespace HaltNine.Booth
{
    /// <summary>
    /// The texts of the screens. Sentences about people, rules, results and tools come from
    /// <see cref="GameText"/>, labels and buttons from content/strings/en/interface.json.
    /// </summary>
    internal sealed class Words
    {
        private readonly IReadOnlyDictionary<string, string> _labels;

        public Words(GameContent content)
        {
            Game = new GameText(content);
            _labels = content.Strings;
        }

        public GameText Game { get; }

        /// <summary>A label or a button, by its key without "ui.".</summary>
        public string Ui(string key, params (string Slot, object Value)[] slots)
        {
            string text = _labels["ui." + key];
            foreach ((string slot, object value) in slots)
            {
                text = text.Replace("{" + slot + "}", value is long || value is int ? Number(System.Convert.ToInt64(value)) : value.ToString());
            }

            return text;
        }

        public static string Number(long number) => number.ToString("#,0", CultureInfo.InvariantCulture);

        /// <summary>The value of a fact, starting with a capital.</summary>
        public string Value(Fact fact)
        {
            return Capital(Game.ValueOf(fact));
        }

        /// <summary>The label of a number with the sum of its digits, because the rulebook asks for that sum.</summary>
        public string Digits(string label, Fact fact) =>
            Ui("digits", ("label", label), ("sum", Game.ValueOf(fact).Where(char.IsDigit).Sum(c => c - '0')));

        /// <summary>A fact in one short line, for the strip where facts are held against each other.</summary>
        public string Short(Fact fact) => Game.Detail(fact).ToString();

        private static string Capital(string text) => text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text.Substring(1);
    }
}
