#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Halt.Core.Board;
using Halt.Core.Desk.Cases;
using Halt.Core.Desk.Facts;

namespace Halt.Content
{
    // One sentence for a long press on anything. The texts of seals are in content/seals.
    public sealed partial class GameText
    {
        /// <summary>From the top.</summary>
        private static readonly string[] RowNames = { "top", "middle", "bottom" };

        /// <param name="tool">One of <see cref="Halt.Core.Desk.DeskTool"/>.</param>
        public string AboutTool(string tool) => _table.Text("about." + tool);

        public string About(Verdict stamp) => Explained("stamp", stamp);

        /// <summary>
        /// Why a stamp is not in use, for one where <see cref="Halt.Core.Desk.StampView.IsInUse"/> is false. Show it
        /// when somebody reaches for the stamp.
        /// </summary>
        public string WhyNotInUse(Verdict stamp) => Explained("unused_stamp", stamp);

        public string About(Suit suit) => Explained("suit", suit);

        /// <summary>With what the pattern is worth.</summary>
        public string About(PatternKind pattern)
        {
            PatternValue value = _rules.Board.ValueOf(pattern);
            return Explained("pattern", pattern, new Slot("proof", value.Proof), new Slot("weight", value.Weight));
        }

        public string About(DocumentKind paper) => Explained("paper", paper);

        /// <summary>For the details of a passenger. Lines of the rulebook explain themselves.</summary>
        public string About(FactField field) => Explained("field", field);

        public string About(GameWord word) => Explained(
            "word", word, new Slot("bonus", _rules.Board.TrueSuitBonus), new Slot("price", _rules.Board.ReflipPrice));

        /// <summary>What a seal changes about today in one short line, for the offer at Dawn. What it does exactly is in its own text.</summary>
        public string Today(SealDefinition seal) => string.Join(" ", seal.Effects.Select(effect => Today(effect.Ask)));

        private string Today(SealAsk ask)
        {
            var slots = new List<Slot> { new Slot("number", ask.Number) };
            if (ask.Suit is { } suit)
            {
                slots.Add(new Slot("suit", NameOf(suit)));
            }

            if (ask.Row is { } row)
            {
                slots.Add(new Slot("row", _table.Text("row." + RowNames[row])));
            }

            if (ask.Pattern is { } pattern)
            {
                slots.Add(new Slot("pattern", NameOf(pattern)));
            }

            return _table.Text("seal_today." + TextTable.KeyOf(ask.Kind), slots.ToArray());
        }

        private string Explained(string group, Enum value, params Slot[] slots) =>
            _table.Text("about." + group + "." + TextTable.KeyOf(value), slots);
    }
}
