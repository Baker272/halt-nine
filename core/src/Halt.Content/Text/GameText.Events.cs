#nullable enable
using System;
using System.Globalization;
using System.Linq;
using Halt.Core.Board;
using Halt.Core.Desk;
using Halt.Core.Events;
using Halt.Core.Flow;

namespace Halt.Content
{
    // What just happened, and the maths of the Board.
    public sealed partial class GameText
    {
        /// <summary>The form of a line for when somebody got on after the conductor's count.</summary>
        private const string Late = ".late";

        /// <summary>
        /// One line for anything that can happen. What a passenger answers or says to a stamp comes from
        /// <see cref="Reply"/> and <see cref="Reaction"/>, and the rest of a closed case from <see cref="Summary"/>.
        /// </summary>
        public TextLine Describe(GameEvent happened) => happened switch
        {
            PhaseStarted e => _table.Line("event.phase." + TextTable.KeyOf(e.Phase), new Slot("day", e.Day)),
            TrainArrived e => _table.Line("event.train_arrived" + (e.Tally.HasUncounted ? Late : ""), CountsOf(e.Tally)),
            PassengerCalled e => _table.Line("event.passenger_called" + (e.WasCounted ? "" : Late), new Slot("number", e.Number)),
            BagWeighed e => _table.Line("event.bag_weighed", Filled("weight", e.Shown[0])),
            BagOpened _ => _table.Line("event.bag_opened"),
            XRayTaken _ => _table.Line("event.xray_taken"),
            BagWasCut e => _table.Line(e.Found.Count == 0 ? "event.bag_was_cut.nothing" : "event.bag_was_cut.found"),
            QuestionAnswered _ => _table.Line("event.question_answered"),
            CitationsChanged e => Claims(e.Citations.Count),
            PassengerStamped e => Headline(e.Result),
            TrainLeft e => Counted("event.train_left", e.Unprocessed.Count),
            BoardOpened e => _table.Line("event.board_opened", new Slot("duty", e.Duty)),
            EvidencePinned e => _table.Line("event.evidence_pinned", Join(PlaceOf(e.Cell), new Slot("flap", NameOf(e.Flap)))),
            EvidenceUnpinned e => _table.Line("event.evidence_unpinned", PlaceOf(e.Cell)),
            FlapsFlipped e => Counted("event.flaps_flipped", e.Cells.Count),
            LockChanged e => _table.Line(e.Locked ? "event.lock_changed.locked" : "event.lock_changed.free", PlaceOf(e.Cell)),
            PullScored e => _table.Line(
                "event.pull_scored",
                new Slot("pull", e.Pull),
                new Slot("score", e.Result.Sheet.Total.Value),
                new Slot("total", e.Total.Value),
                new Slot("duty", e.Duty)),
            BoardClosed e => _table.Line(e.DutyMet ? "event.board_closed.met" : "event.board_closed.missed"),
            EvidenceFiled e => _table.Line("event.evidence_filed", new Slot("flap", NameOf(e.Flap))),
            SealTaken e => _table.Line("event.seal_taken", new Slot("seal", NameOfSeal(e.SealId))),
            EvidenceArchived e => Counted("event.evidence_archived", e.Count),
            _ => throw new ArgumentException("There is no text for " + happened.GetType().Name + ".", nameof(happened)),
        };

        /// <summary>The whole tally in one line, with who is left. Show it for as long as the train is there.</summary>
        public TextLine Tally(TallyView tally) => _table.Line("tally.left" + (tally.IsUncountedLeft ? Late : ""), CountsOf(tally));

        /// <summary>One row of the tally in words, for a slate with signs and for a screen reader.</summary>
        public TextLine Tally(TallyRow row) => _table.Line(
            "tally.row." + TextTable.KeyOf(row.Suit), new Slot("left", row.Left), new Slot("all", row.Count));

        /// <summary>The one who got on after the count, for a mark on the slate and for a screen reader. Null when everybody was counted.</summary>
        public TextLine? Uncounted(TallyView tally) =>
            !tally.HasUncounted ? null : _table.Line(tally.IsUncountedLeft ? "tally.late.waiting" : "tally.late.seen");

        /// <summary>How many claims this case has and how many it has room for. Show it from the moment somebody steps up.</summary>
        public TextLine Claims(PassengerView person) => Claims(person.Citations.Count);

        /// <summary>What one step of the count-up adds.</summary>
        public TextLine Describe(ScoreStep step)
        {
            var proof = new Slot("proof", step.Proof);
            var weight = new Slot("weight", step.Weight);
            switch (step.Kind)
            {
                case ScoreStepKind.Pattern:
                    return _table.Line("step.pattern", new Slot("pattern", NameOf(step.Pattern!.Value)), proof, weight);
                case ScoreStepKind.Flap:
                    return _table.Line("step.flap", new Slot("pattern", NameOf(step.Pattern!.Value)), proof);
                case ScoreStepKind.HighestFlap:
                    return _table.Line("step.highest_flap", new Slot("total", step.TotalAfter.Value));
                case ScoreStepKind.Multiplier:
                    return _table.Line("step.multiplier", new Slot("seal", NameOfSeal(step.SealId!)), new Slot("factor", Factor(step.Multiplier)));
                default:
                    string form = step.Proof == 0 ? "weight" : step.Weight == 0 ? "proof" : "both";
                    return _table.Line("step.seal." + form, new Slot("seal", NameOfSeal(step.SealId!)), proof, weight);
            }
        }

        /// <summary>The numbers after a step, such as "25 x 4 = 100". Multipliers only change the last one.</summary>
        public string Maths(ScoreStep step) => _table.Text(
            "step.maths", new Slot("proof", step.ProofAfter), new Slot("weight", step.WeightAfter), new Slot("total", step.TotalAfter.Value));

        private static Slot[] CountsOf(TallyView tally) => tally.Rows
            .SelectMany(row => new[] { new Slot(TextTable.KeyOf(row.Suit) + "_left", row.Left), new Slot(TextTable.KeyOf(row.Suit), row.Count) })
            .ToArray();

        private TextLine Claims(int number) =>
            _table.Line("event.citations_changed", new Slot("number", number), new Slot("most", Cite.MostForOneCase));

        private TextLine Counted(string key, int number) => _table.Line(_table.FormFor(key, number), new Slot("number", number));

        private static Slot[] PlaceOf(int cell) => new[]
        {
            new Slot("row", BoardGrid.RowOf(cell) + 1), new Slot("column", (cell % BoardGrid.Columns) + 1),
        };

        /// <summary>Thousandths as people write them: 2000 is 2 and 1250 is 1.25.</summary>
        private static string Factor(long thousandths)
        {
            string whole = (thousandths / 1000).ToString(CultureInfo.InvariantCulture);
            string rest = (thousandths % 1000).ToString("000", CultureInfo.InvariantCulture).TrimEnd('0');
            return rest.Length == 0 ? whole : whole + "." + rest;
        }
    }
}
