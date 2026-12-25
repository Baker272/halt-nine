#nullable enable
using System;
using System.Collections.Generic;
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
                    return now.Board.ReflipPrice > 0
                        ? Say(HintKind.Pressure, _table.Line("hint.pressure.what"), _table.Line("hint.pressure.zero"), _table.Line("hint.pressure.left", Price(now)))
                        : Say(HintKind.Pressure, _table.Line("hint.pressure.what"), _table.Line("hint.pressure.zero"));
                case Phase.Board when now.Day == 1 && now.Board.Results.Count == 0:
                    return FirstPull(now);
                case Phase.Board when now.Day <= RunLayout.DaysPerCircuit && now.Board.Results.Count == 0 && CanPinExhibit(now):
                    return Say(HintKind.Exhibit, AboutExhibit(now));
                case Phase.DayOver when !now.Board.DutyMet:
                    return now.Board.ReflipPrice > 0
                        ? Say(HintKind.MissedDuty, _table.Line("hint.missed_duty"), _table.Line("hint.missed_duty.tools"))
                        : Say(HintKind.MissedDuty, _table.Line("hint.missed_duty"));
                default:
                    return null;
            }
        }

        private Hint? FirstPull(Observation now)
        {
            BoardView board = now.Board;
            if (board.Stage == BoardStage.Pinning)
            {
                if (now.Flaps.Evidence.Count > 0 && board.PinsAllowed > 0 && !board.Cells.Any(c => c.IsPinned))
                {
                    return Say(
                        HintKind.Pin,
                        _table.Line("hint.pin.worth", new Slot("pattern", NameOf(PatternKind.Trio))),
                        _table.Line("hint.pin.how", new Slot("bonus", _rules.Board.TrueSuitBonus)));
                }

                return CanPinExhibit(now)
                    ? Say(HintKind.Exhibit, AboutExhibit(now).Append(_table.Line("hint.pull")).ToArray())
                    : Say(HintKind.Pull, _table.Line("hint.pull"));
            }

            if (board.Stage != BoardStage.Flipping)
            {
                return null;
            }

            if (board.ReflipsLeft == 0)
            {
                return board.ReflipPrice > 0
                    ? Say(HintKind.Score, _table.Line("hint.reflip.price", Price(now), PressureLeft(now)), _table.Line("hint.score"))
                    : Say(HintKind.Score, _table.Line("hint.score"));
            }

            if (board.Cells.Any(c => c.IsLocked))
            {
                return Say(HintKind.Reflip, AboutReflips(now).ToArray());
            }

            ScoreStep? pattern = board.Preview!.Steps.FirstOrDefault(step => step.Kind == ScoreStepKind.Pattern);
            TextLine first = pattern == null
                ? _table.Line("hint.lock.nothing")
                : _table.Line(
                    "hint.lock.pattern",
                    new Slot("pattern", NameOf(pattern.Pattern!.Value)),
                    new Slot("proof", pattern.Proof),
                    new Slot("weight", pattern.Weight));
            var lines = new List<TextLine> { first, _table.Line("hint.lock.how") };
            if (board.FreeReflipsLeft == 0)
            {
                // Somebody who locks nothing pays as well.
                lines.Add(_table.Line("hint.reflip.price", Price(now), PressureLeft(now)));
            }

            return new Hint(HintKind.Lock, lines, pattern?.Cells ?? Array.Empty<int>());
        }

        private IEnumerable<TextLine> AboutReflips(Observation now)
        {
            BoardView board = now.Board;
            if (board.FreeReflipsLeft == 0)
            {
                yield return _table.Line("hint.reflip.paid", Price(now), PressureLeft(now));
                yield return _table.Line("hint.reflip.keep");
                yield break;
            }

            yield return _table.Line(_table.FormFor("hint.reflip", board.FreeReflipsLeft), new Slot("number", board.FreeReflipsLeft));
            if (board.ReflipPrice > 0)
            {
                yield return _table.Line("hint.reflip.then_paid", Price(now));
            }
        }

        private TextLine[] AboutExhibit(Observation now) => new[]
        {
            _table.Line("hint.exhibit.what"),
            _table.Line("hint.exhibit.pins", new Slot("number", now.Board.PinsAllowed)),
        };

        /// <summary>True while an Exhibit and a flap for it are there and this pull has room for both.</summary>
        private static bool CanPinExhibit(Observation now)
        {
            int pinned = now.Board.Cells.Count(c => c.IsPinned);
            return now.Board.Stage == BoardStage.Pinning && now.Board.ExhibitsLeft > 0 &&
                pinned < now.Board.PinsAllowed && pinned < now.Flaps.Evidence.Count;
        }

        private static Slot Price(Observation now) => new Slot("price", now.Board.ReflipPrice);

        private static Slot PressureLeft(Observation now) => new Slot("pressure", now.Board.Pressure);

        private static Hint Say(HintKind kind, params TextLine[] lines) => new Hint(kind, lines, Array.Empty<int>());
    }
}
