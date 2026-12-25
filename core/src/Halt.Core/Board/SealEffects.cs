#nullable enable
using System.Collections.Generic;

namespace Halt.Core.Board
{
    /// <summary>Adds Proof each time a flap of one suit scores.</summary>
    public sealed class ProofPerFlap : SealEffect
    {
        private readonly Suit _suit;
        private readonly int _proof;

        public ProofPerFlap(Suit suit, int proof)
            : base(new SealAsk(SealAskKind.SuitFlaps, suit))
        {
            _suit = suit;
            _proof = proof;
        }

        internal override ScorePass Pass => ScorePass.AddProof;

        internal override long Amount(ScoredPull pull)
        {
            long amount = 0;
            foreach ((Flap flap, _) in pull.ScoringFlaps())
            {
                amount += flap.Suit == _suit ? _proof : 0;
            }

            return amount;
        }
    }

    /// <summary>Adds Proof each time a pinned flap scores that was filed under one suit.</summary>
    public sealed class ProofPerPinnedFlap : SealEffect
    {
        private readonly Suit _suit;
        private readonly int _proof;

        /// <param name="suit">The suit it was filed under, not its true one.</param>
        /// <param name="proof">Added each time.</param>
        public ProofPerPinnedFlap(Suit suit, int proof)
            : base(new SealAsk(SealAskKind.SuitPins, suit))
        {
            _suit = suit;
            _proof = proof;
        }

        internal override ScorePass Pass => ScorePass.AddProof;

        internal override long Amount(ScoredPull pull)
        {
            long amount = 0;
            foreach ((Flap flap, bool isPinned) in pull.ScoringFlaps())
            {
                amount += isPinned && flap.Suit == _suit ? _proof : 0;
            }

            return amount;
        }
    }

    /// <summary>Each time a pinned flap scores, adds its value some more times.</summary>
    public sealed class PinnedValueAgain : SealEffect
    {
        private readonly int _times;

        public PinnedValueAgain(int times)
            : base(new SealAsk(SealAskKind.AnyPins))
        {
            _times = times;
        }

        internal override ScorePass Pass => ScorePass.AddProof;

        internal override long Amount(ScoredPull pull)
        {
            long amount = 0;
            foreach ((Flap flap, bool isPinned) in pull.ScoringFlaps())
            {
                amount += isPinned ? (long)flap.Value * _times : 0;
            }

            return amount;
        }
    }

    /// <summary>Adds Weight for each pattern of one kind, or of any kind.</summary>
    public sealed class WeightPerPattern : SealEffect
    {
        private readonly PatternKind? _pattern;
        private readonly int _weight;
        private readonly Suit? _suit;

        /// <param name="pattern">Null counts every pattern.</param>
        /// <param name="weight">Added for each.</param>
        /// <param name="suit">Null counts every suit. A Clean Sheet has none.</param>
        public WeightPerPattern(PatternKind? pattern, int weight, Suit? suit = null)
            : base(new SealAsk(KindOf(pattern, suit), suit, pattern: pattern))
        {
            _suit = suit;
            _pattern = pattern;
            _weight = weight;
        }

        internal override ScorePass Pass => ScorePass.AddWeight;

        internal override long Amount(ScoredPull pull)
        {
            long amount = 0;
            foreach (Pattern pattern in pull.Patterns)
            {
                bool counts = (_pattern == null || pattern.Kind == _pattern) && (_suit == null || pull.SuitOf(pattern) == _suit);
                amount += counts ? _weight : 0;
            }

            return amount;
        }

        private static SealAskKind KindOf(PatternKind? pattern, Suit? suit) => pattern == null
            ? suit == null ? SealAskKind.AnyPattern : SealAskKind.SuitPatterns
            : suit == null ? SealAskKind.Pattern : SealAskKind.PatternInSuit;
    }

    /// <summary>Adds Weight for each pattern that lies fully in one row.</summary>
    public sealed class WeightPerPatternInRow : SealEffect
    {
        private readonly int _row;
        private readonly int _weight;
        private readonly Suit? _suit;

        /// <param name="row">Counts from 0 at the top.</param>
        /// <param name="weight">Added for each.</param>
        /// <param name="suit">Null counts every suit. A Clean Sheet has none.</param>
        public WeightPerPatternInRow(int row, int weight, Suit? suit = null)
            : base(new SealAsk(suit == null ? SealAskKind.Row : SealAskKind.SuitInRow, suit, row))
        {
            _suit = suit;
            _row = row;
            _weight = weight;
        }

        internal override ScorePass Pass => ScorePass.AddWeight;

        internal override long Amount(ScoredPull pull)
        {
            long amount = 0;
            foreach (Pattern pattern in pull.Patterns)
            {
                // Cells are in rising order, so the first and the last say where the rest are.
                bool inRow = BoardGrid.RowOf(pattern.Cells[0]) == _row && BoardGrid.RowOf(pattern.Cells[pattern.Cells.Count - 1]) == _row;
                amount += inRow && (_suit == null || pull.SuitOf(pattern) == _suit) ? _weight : 0;
            }

            return amount;
        }
    }

    /// <summary>Multiplies when enough different suits score.</summary>
    public sealed class TimesIfSuitsScore : SealEffect
    {
        private readonly int _atLeast;
        private readonly int _thousandths;

        public TimesIfSuitsScore(int atLeast, int thousandths)
            : base(new SealAsk(SealAskKind.ManySuits, number: atLeast))
        {
            _atLeast = atLeast;
            _thousandths = thousandths;
        }

        internal override ScorePass Pass => ScorePass.Multiply;

        internal override long Amount(ScoredPull pull)
        {
            var suits = new HashSet<Suit>();
            foreach ((Flap flap, _) in pull.ScoringFlaps())
            {
                suits.Add(flap.Suit);
            }

            return suits.Count >= _atLeast ? _thousandths : TimesOne;
        }
    }

    /// <summary>Multiplies when pinned flaps score in enough different rows.</summary>
    public sealed class TimesIfPinsScoreInRows : SealEffect
    {
        private readonly int _atLeast;
        private readonly int _thousandths;

        public TimesIfPinsScoreInRows(int atLeast, int thousandths)
            : base(new SealAsk(SealAskKind.PinsInRows, number: atLeast))
        {
            _atLeast = atLeast;
            _thousandths = thousandths;
        }

        internal override ScorePass Pass => ScorePass.Multiply;

        internal override long Amount(ScoredPull pull)
        {
            var rows = new HashSet<int>();
            foreach (Pattern pattern in pull.Patterns)
            {
                foreach (int cell in pattern.Cells)
                {
                    if (pull.IsPinned(cell))
                    {
                        rows.Add(BoardGrid.RowOf(cell));
                    }
                }
            }

            return rows.Count >= _atLeast ? _thousandths : TimesOne;
        }
    }

    /// <summary>Multiplies one pull of the day.</summary>
    public sealed class TimesOnPull : SealEffect
    {
        private readonly int _pull;
        private readonly int _thousandths;

        /// <param name="pull">1 for the first pull of the day.</param>
        public TimesOnPull(int pull, int thousandths)
            : base(new SealAsk(SealAskKind.OnePull, number: pull))
        {
            _pull = pull;
            _thousandths = thousandths;
        }

        internal override ScorePass Pass => ScorePass.Multiply;

        internal override long Amount(ScoredPull pull) => pull.Number == _pull ? _thousandths : TimesOne;
    }
}
