#nullable enable
using System.Collections.Generic;
using System.Linq;
using Halt.Core.Desk.Cases;
using Halt.Core.Desk.Facts;

namespace Halt.Content
{
    public sealed partial class GameText
    {
        /// <summary>
        /// The whole rulebook of a day, sorted the way somebody at a desk looks things up. Every line of
        /// <see cref="Halt.Core.Desk.DeskView.Rulebook"/> is in it exactly once.
        /// </summary>
        public IReadOnlyList<RulebookSection> Rulebook(IReadOnlyList<Fact> lines)
        {
            var sections = new List<RulebookSection>();
            TextLine[] today = LinesOf(FactField.Today, FactField.RequiredDocument);
            IEnumerable<TextLine> always = new[] { "tally.rule.counts", "tally.rule.right", "tally.rule.late", "claims.rule.wrong" }.Select(key => _table.Line(key));
            sections.Add(Section("today", today.Concat(always).ToArray()));
            Add("dates", FactField.DaysPerMonth, FactField.MonthsPerYear);
            foreach (IGrouping<string, Fact> region in lines.Where(IsAboutRegion).GroupBy(line => line.Subject))
            {
                string title = _table.Text("section.region", new Slot("region", _rules.World.NameOf(region.Key)));
                sections.Add(new RulebookSection(title, null, region.Select(Rule).ToArray()));
            }

            TextLine[] stops = lines.Where(line => line.Ref.Field == FactField.Stop).Select(stop => StopWithLandmark(stop, lines)).ToArray();
            sections.Add(Section("stops", stops));
            Add("face", FactField.FreeToChange, FactField.HeightAllowance);
            Add("luggage", FactField.WeightAllowance, FactField.LeanAllowance, FactField.ShadowAllowance);
            Add("story", FactField.PapersToBackAStory);
            Add(
                "stamps", FactField.StampForPapers, FactField.StampForHiding, FactField.StampForClassB, FactField.StampForStory,
                FactField.StampForIdentity, FactField.StampForClassA);
            Add("order", FactField.StampOrder);
            Add("class_a", FactField.ForbiddenClassA);
            Add("class_b", FactField.ForbiddenClassB);
            TextLine[] board = AtTheBoard().ToArray();
            if (board.Length > 0)
            {
                sections.Add(Section("board", board));
            }

            return sections;

            void Add(string name, params FactField[] fields) =>
                sections.Add(Section(name, LinesOf(fields)));

            TextLine[] LinesOf(params FactField[] fields) =>
                fields.SelectMany(field => lines.Where(line => line.Ref.Field == field)).Select(Rule).ToArray();
        }

        /// <summary>One line of the rulebook as a sentence that can stand alone.</summary>
        public TextLine Rule(Fact line)
        {
            FactField field = line.Ref.Field;
            string key = "rule." + TextTable.KeyOf(field);
            if (field == FactField.ShadowAllowance || field == FactField.PapersToBackAStory)
            {
                key = _table.FormFor(key, line.Value.Number);
            }

            // Only regions and towns have lines of their own.
            string subject = line.Subject.Length == 0 ? "" : _rules.World.NameOf(line.Subject);
            return _table.Line(key, Filled("value", line), new Slot("region", subject), new Slot("place", subject));
        }

        /// <summary>What the desk earns for the Board, besides Evidence.</summary>
        private IEnumerable<TextLine> AtTheBoard()
        {
            if (_rules.Board.ReflipPrice > 0)
            {
                yield return _table.Line("board.rule.reflip", new Slot("price", _rules.Board.ReflipPrice));
            }

            if (_rules.Board.MostExhibitPins > 0)
            {
                yield return _table.Line("board.rule.exhibit");
                yield return _table.Line("board.rule.exhibit_pin", new Slot("number", _rules.Board.MostExhibitPins));
            }
        }

        private static bool IsAboutRegion(Fact line) =>
            line.Ref.Field is FactField.SealShape or FactField.ClosedOn or FactField.SerialMultiple or FactField.GraceDays;

        private TextLine StopWithLandmark(Fact stop, IReadOnlyList<Fact> lines)
        {
            Fact? landmark = lines.FirstOrDefault(line => line.Ref.Field == FactField.Landmark && line.Subject == stop.Value.Text);
            return landmark == null ? Rule(stop) : _table.Line("rule.landmark", Filled("place", stop), Filled("value", landmark));
        }

        private RulebookSection Section(string name, IReadOnlyList<TextLine> lines)
        {
            string note = "section." + name + ".note" + (name == "stamps" && _rules.Desk.IsInUse(Verdict.Settle) ? ".with_settle" : "");
            return new RulebookSection(_table.Text("section." + name), _table.Has(note) ? _table.Text(note) : null, lines);
        }
    }
}
