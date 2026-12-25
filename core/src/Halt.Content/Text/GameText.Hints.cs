#nullable enable
using System;
using System.Linq;
using Halt.Core;
using Halt.Core.Board;
using Halt.Core.Flow;

namespace Halt.Content
{
    // What a first run explains along the way.
    public sealed partial class GameText
    {
        /// <summary>
        /// What to explain right now. Null most of the time, and always outside a first run. It follows from
        /// what the player sees, so it stays until they did it and is the same after a break.
        /// </summary>
        public Hint? HintFor(Observation now)
        {
            if (!now.Options.IsFirstRun)
            {
                return null;
            }

            switch (now.Phase)
            {
                case Phase.Train when now.Day == 1 && now.Desk.Results.Count == 0:
                    return Say(HintKind.Pressure, _table.Line("hint.pressure.what"), _table.Line("hint.pressure.zero"));
                case Phase.Board when now.Day == 1 && now.Board.Results.Count == 0:
                    return FirstPull(now);
                case Phase.DayOver when !now.Board.DutyMet:
                    return Say(HintKind.MissedDuty, _table.Line("hint.missed_duty"));
                default:
                    return null;
            }
        }

        private Hint? FirstPull(Observation now)
        {
            BoardView board = now.Board;
            if (board.Stage == BoardStage.Pinning)
            {
                return now.Flaps.Evidence.Count > 0 && board.PinsAllowed > 0 && !board.Cells.Any(c => c.IsPinned)
                    ? Say(
                        HintKind.Pin,
                        _table.Line("hint.pin.worth", new Slot("pattern", NameOf(PatternKind.Trio))),
                        _table.Line("hint.pin.how", new Slot("bonus", _rules.Board.TrueSuitBonus)))
                    : Say(HintKind.Pull, _table.Line("hint.pull"));
            }

            if (board.Stage != BoardStage.Flipping)
            {
                return null;
            }

            if (board.ReflipsLeft == 0)
            {
                return Say(HintKind.Score, _table.Line("hint.score"));
            }

            if (board.Cells.Any(c => c.IsLocked))
            {
                return Say(HintKind.Reflip, board.FreeReflipsLeft > 0
                    ? _table.Line(_table.FormFor("hint.reflip", board.FreeReflipsLeft), new Slot("number", board.FreeReflipsLeft))
                    : _table.Line("hint.reflip.paid", new Slot("price", board.ReflipPrice), new Slot("pressure", board.Pressure)));
            }

            ScoreStep? pattern = board.Preview!.Steps.FirstOrDefault(step => step.Kind == ScoreStepKind.Pattern);
            TextLine first = pattern == null
                ? _table.Line("hint.lock.nothing")
                : _table.Line(
                    "hint.lock.pattern",
                    new Slot("pattern", NameOf(pattern.Pattern!.Value)),
                    new Slot("proof", pattern.Proof),
                    new Slot("weight", pattern.Weight));
            return new Hint(HintKind.Lock, new[] { first, _table.Line("hint.lock.how") }, pattern?.Cells ?? Array.Empty<int>());
        }

        private static Hint Say(HintKind kind, params TextLine[] lines) => new Hint(kind, lines, Array.Empty<int>());
    }
}
