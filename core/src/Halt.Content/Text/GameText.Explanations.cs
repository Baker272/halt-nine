#nullable enable
using System;
using Halt.Core.Board;
using Halt.Core.Desk.Cases;
using Halt.Core.Desk.Facts;

namespace Halt.Content
{
    // One sentence for a long press on anything. The texts of seals are in content/seals.
    public sealed partial class GameText
    {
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

        private string Explained(string group, Enum value, params Slot[] slots) =>
            _table.Text("about." + group + "." + TextTable.KeyOf(value), slots);
    }
}
