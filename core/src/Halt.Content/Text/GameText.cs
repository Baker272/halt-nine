#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Halt.Core;
using Halt.Core.Board;
using Halt.Core.Desk.Cases;
using Halt.Core.Desk.Facts;
using Halt.Core.Flow;
using Halt.Core.Rules;
using Halt.Core.World;

namespace Halt.Content
{
    /// <summary>
    /// Every sentence that a player reads about people, rules, results and tools. It turns facts and ids
    /// into the texts of content/strings and never works anything out about a case. Labels and buttons of
    /// the screens are in <see cref="GameContent.Strings"/>.
    /// </summary>
    public sealed partial class GameText
    {
        private readonly TextTable _table;
        private readonly GameRules _rules;

        public GameText(GameContent content)
        {
            _table = new TextTable(content.Strings);
            _rules = content.Rules;
        }

        // Names start with a capital, ready to stand alone.
        public string NameOf(DocumentKind paper) => Named("paper", paper);

        public string NameOf(FactField field) => Named("field", field);

        public string NameOf(Verdict stamp) => Named("stamp", stamp);

        public string NameOf(Suit suit) => Named("suit", suit);

        public string NameOf(PatternKind pattern) => Named("pattern", pattern);

        public string NameOf(PassengerType type) => Named("type", type);

        public string NameOf(TellKind tell) => Named("tell_name", tell);

        public string NameOf(Phase phase) => Named("phase", phase);

        public string NameOf(GameWord word) => Named("word", word);

        /// <summary>A hiding place by its name in the core, such as false_bottom.</summary>
        public string NameOfHidingPlace(string name) => Template.Capitalised(_table.Text("space." + name));

        /// <summary>A flap in short, such as Goods 5.</summary>
        public string NameOf(Flap flap) => flap.Suit == Suit.Soot
            ? NameOf(flap.Suit)
            : _table.Text("flap.value", new Slot("suit", NameOf(flap.Suit)), new Slot("number", flap.Value));

        /// <summary>The value of a fact alone, such as "12 days" or "Pellgate", as it stands inside a sentence.</summary>
        public string ValueOf(Fact fact) => IsShadow(fact.Ref.Field)
            ? _table.Text(fact.Value.Number == 0 ? "value.shadow.empty" : "value.shadow.dark", new Slot("number", fact.Value.Number))
            : ValueOf(fact.Value);

        /// <summary>A fact with its label, as on a paper or on the scale. Lines of the rulebook come out as sentences.</summary>
        public TextLine Detail(Fact fact)
        {
            if (fact.Ref.Source == FactSource.Rulebook)
            {
                return Rule(fact);
            }

            string field = _table.Text("field." + TextTable.KeyOf(fact.Ref.Field));
            switch (fact.Ref.Source)
            {
                case FactSource.Bag:
                    return _table.Line("detail.goods", Filled("goods", fact));
                case FactSource.Plate:
                    return _table.Line("detail.shadow", SpaceOf(fact), Filled("value", fact));
                case FactSource.Scale when fact.Ref.Index != 0:
                    return _table.Line("detail.expected", new Slot("label", field), Filled("value", fact));
                default:
                    return _table.Line("detail.line", new Slot("label", field), Filled("value", fact));
            }
        }

        /// <summary>Why a command was not possible.</summary>
        public string Refusal(Rejection reason) => _table.Text("refusal." + TextTable.KeyOf(reason));

        private string Named(string group, Enum value) => Template.Capitalised(_table.Text(group + "." + TextTable.KeyOf(value)));

        private string ValueOf(FactValue value)
        {
            int number = value.Number;
            switch (value.Kind)
            {
                case FactKind.Date:
                    return _table.Text(
                        "value.date",
                        new Slot("weekday", _table.Text("weekday." + Calendar.WeekdayOf(number) + ".short")),
                        new Slot("day", Calendar.DayOfMonth(number)),
                        new Slot("month", Calendar.MonthOf(number)),
                        new Slot("year", Calendar.YearOf(number)));
                case FactKind.Weekday:
                    return _table.Text("weekday." + number);
                case FactKind.Weight:
                    return _table.Text("value.weight", new Slot("number", number));
                case FactKind.Height:
                    return _table.Text("value.height", new Slot("number", number));
                case FactKind.Days:
                    return _table.Text(_table.FormFor("value.days", number), new Slot("number", number));
                case FactKind.SideLean:
                case FactKind.DepthLean:
                    string side = number == 0 ? "level" : number < 0 ? "left" : "right";
                    return _table.Text("value." + TextTable.KeyOf(value.Kind) + "." + side, new Slot("number", Math.Abs(number)));
                case FactKind.Document:
                    return _table.Text("paper." + TextTable.KeyOf((DocumentKind)number));
                case FactKind.Reply:
                    return _table.Text("value.reply." + TextTable.KeyOf((Reply)number));
                case FactKind.Field:
                    return _table.Text("field." + TextTable.KeyOf((FactField)number));
                case FactKind.Verdict:
                    return _table.Text("stamp." + TextTable.KeyOf((Verdict)number));
                case FactKind.Number:
                    return new Slot("number", number).Text;
                case FactKind.Name:
                    return value.Text;
                default:
                    return _rules.World.NameOf(value.Text);
            }
        }

        private static bool IsShadow(FactField field) => field == FactField.Shadow || field == FactField.ShadowAllowance;

        /// <summary>A slot that shows a fact and can be tapped.</summary>
        private Slot Filled(string name, Fact fact) => new Slot(name, ValueOf(fact), fact);

        /// <summary>The hiding place that a shadow is about.</summary>
        private Slot SpaceOf(Fact shadow) => new Slot("space", _table.Text("space." + shadow.Subject), shadow);

        private string NameOfSeal(string sealId) => _rules.Seals.First(s => s.Id == sealId).Name;

        private static Slot[] Join(IEnumerable<Slot> slots, params Slot[] more) => slots.Concat(more).ToArray();
    }
}
