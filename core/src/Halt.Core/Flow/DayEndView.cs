#nullable enable
using System;
using System.Collections.Generic;
using Halt.Core.Board;
using Halt.Core.Desk.Cases;
using Halt.Core.Rules;
using Halt.Core.State;

namespace Halt.Core.Flow
{
    /// <summary>
    /// What mattered today, for the end of the day. Nothing in it is stored: it follows from the closed
    /// cases and the scored pulls, and every number is one the player could work out.
    /// </summary>
    public sealed class DayEndView
    {
        internal DayEndView(RunState state, GameRules rules)
        {
            BestPull = FindBestPull(state, rules);
            Exhibits = new ExhibitsView(state, rules);
            Score total = state.Board.Total;
            DutyMissedBy = Math.Max(0, state.Board.Duty - total.Value);
            IsLastDay = state.Flow.Day >= RunLayout.Days;
        }

        /// <summary>The pull with the highest score, the first of them when two are equal. Null when the lever was never pulled.</summary>
        public BestPullView? BestPull { get; }

        /// <summary>What today's finds were worth at the Board.</summary>
        public ExhibitsView Exhibits { get; }

        /// <summary>How much was missing. 0 when the Duty is met. Missing it costs nothing yet.</summary>
        public long DutyMissedBy { get; }

        /// <summary>True when no other day follows.</summary>
        public bool IsLastDay { get; }

        private static BestPullView? FindBestPull(RunState state, GameRules rules)
        {
            IReadOnlyList<PullResult> pulls = state.Board.Results;
            int best = -1;
            for (int i = 0; i < pulls.Count; i++)
            {
                if (best < 0 || pulls[i].Sheet.Total.CompareTo(pulls[best].Sheet.Total) > 0)
                {
                    best = i;
                }
            }

            return best < 0 ? null : new BestPullView(best + 1, pulls[best], state, rules);
        }
    }

    /// <summary>The best pull of a day and what each piece of Evidence did for it.</summary>
    public sealed class BestPullView
    {
        internal BestPullView(int number, PullResult result, RunState state, GameRules rules)
        {
            Number = number;
            Result = result;
            var evidence = new List<PinnedEvidence>();
            List<(CaseResult From, Flap Flap)> earned = PullResult.EarnedToday(state.Desk.Results);
            for (int cell = 0; cell < result.Cells.Count; cell++)
            {
                if (!result.Cells[cell].IsPinned)
                {
                    continue;
                }

                int from = result.Earned[cell];
                bool isKnown = from != PullResult.NotEarned && from < earned.Count;
                Score without = BoardArea.SheetFor(Without(result.Cells, new[] { cell }), number, state, rules).Total;
                evidence.Add(new PinnedEvidence(
                    cell, result.Cells[cell].Flap!.Value, result.Sheet.Total, without, isKnown ? earned[from].From : null, isKnown ? earned[from].Flap : (Flap?)null));
            }

            // Sort is not stable, so the cell decides between two that did the same.
            evidence.Sort((a, b) => a.Added != b.Added ? b.Added.CompareTo(a.Added) : a.Cell.CompareTo(b.Cell));
            Evidence = evidence;
        }

        /// <summary>Counted from 1.</summary>
        public int Number { get; }

        /// <summary>The board as it was scored, with its maths.</summary>
        public PullResult Result { get; }

        /// <summary>Everything that was pinned to it, the most important first. Empty when nothing was.</summary>
        public IReadOnlyList<PinnedEvidence> Evidence { get; }

        /// <summary>The Evidence that did the most. Null when no single piece made a difference.</summary>
        public PinnedEvidence? Carrier => Evidence.Count > 0 && Evidence[0].Added > 0 ? Evidence[0] : null;

        /// <summary>The same board with some cells left empty.</summary>
        internal static CellFlap[] Without(IReadOnlyList<CellFlap> cells, IReadOnlyList<int> gone)
        {
            var left = new CellFlap[cells.Count];
            for (int i = 0; i < left.Length; i++)
            {
                left[i] = cells[i];
            }

            foreach (int cell in gone)
            {
                left[cell] = new CellFlap(null, false);
            }

            return left;
        }
    }

    /// <summary>One pinned flap, and what the pull is worth with its cell empty.</summary>
    public sealed class PinnedEvidence
    {
        internal PinnedEvidence(int cell, Flap flap, Score with, Score without, CaseResult? from, Flap? earned)
        {
            Cell = cell;
            Flap = flap;
            ScoreWithout = without;
            Added = Math.Max(0, with.Value - without.Value);
            From = from;
            Tell = from == null || earned == null ? null : FindTell(from, earned.Value.Suit);
        }

        public int Cell { get; }

        /// <summary>As it counted: under the suit it was filed, with the bonus for its true one.</summary>
        public Flap Flap { get; }

        /// <summary>The score of the pull if nothing had been in this cell.</summary>
        public Score ScoreWithout { get; }

        /// <summary>The rest of the score. Flaps share their patterns, so these do not add up to the whole.</summary>
        public long Added { get; }

        /// <summary>The case that paid it. Null when no case of today did.</summary>
        public CaseResult? From { get; }

        /// <summary>What was claimed to earn it. Null for honest people, and for a right stamp with nothing shown.</summary>
        public Tell? Tell { get; }

        /// <summary>The claimed tell of the flap's own suit. Forbidden goods say more than the hiding place they came from.</summary>
        private static Tell? FindTell(CaseResult from, Suit suit)
        {
            Tell? found = null;
            foreach (Tell tell in from.WasProofCancelled ? Array.Empty<Tell>() : from.Tells)
            {
                if (tell.WasFound && tell.Suit == suit && (found == null || (tell.Kind == TellKind.ForbiddenGoods && found.Kind != TellKind.ForbiddenGoods)))
                {
                    found = tell;
                }
            }

            return found;
        }
    }

    /// <summary>The Exhibits of a day and what their pins brought in.</summary>
    public sealed class ExhibitsView
    {
        internal ExhibitsView(RunState state, GameRules rules)
        {
            var cases = new List<CaseResult>();
            if (rules.Board.MostExhibitPins > 0)
            {
                foreach (CaseResult result in state.Desk.Results)
                {
                    if (Exhibit.IsEarnedBy(result))
                    {
                        cases.Add(result);
                    }
                }
            }

            Cases = cases;
            int always = BoardArea.PinsWithoutExhibits(state, rules);
            for (int i = 0; i < state.Board.Results.Count; i++)
            {
                PullResult pull = state.Board.Results[i];
                var pinned = new List<int>();
                for (int cell = 0; cell < pull.Cells.Count; cell++)
                {
                    if (pull.Cells[cell].IsPinned)
                    {
                        pinned.Add(cell);
                    }
                }

                int extra = Math.Min(pinned.Count - always, cases.Count - Used);
                if (extra > 0)
                {
                    Used += extra;
                    Added += Math.Max(0, pull.Sheet.Total.Value - BestWithout(pull, i + 1, pinned, extra, state, rules));
                }
            }
        }

        /// <summary>The cases that gave one, in the order they were closed.</summary>
        public IReadOnlyList<CaseResult> Cases { get; }

        /// <summary>How many were used for a pin.</summary>
        public int Used { get; }

        public int Unused => Cases.Count - Used;

        /// <summary>
        /// What the pins brought in, over all pulls. Each pull is held against the same board with only the usual
        /// number of pins, where the ones that matter least are gone.
        /// </summary>
        public long Added { get; }

        /// <summary>The best score that is left when so many of the pinned cells are empty.</summary>
        private static long BestWithout(PullResult pull, int number, IReadOnlyList<int> pinned, int count, RunState state, GameRules rules)
        {
            long best = 0;
            var gone = new List<int>();
            Choose(0);
            return best;

            void Choose(int first)
            {
                if (gone.Count == count)
                {
                    best = Math.Max(best, BoardArea.SheetFor(BestPullView.Without(pull.Cells, gone), number, state, rules).Total.Value);
                    return;
                }

                for (int i = first; i < pinned.Count; i++)
                {
                    gone.Add(pinned[i]);
                    Choose(i + 1);
                    gone.RemoveAt(gone.Count - 1);
                }
            }
        }
    }
}
