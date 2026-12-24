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

    /// <summary>Each time a pinned flap scores, adds its value some more times.</summary>
    public sealed class PinnedValueAgain : SealEffect
    {
        private readonly int _times;

        public PinnedValueAgain(int times)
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

        /// <param name="pattern">Null counts every pattern.</param>
        public WeightPerPattern(PatternKind? pattern, int weight)
        {
            _pattern = pattern;
            _weight = weight;
        }

        internal override ScorePass Pass => ScorePass.AddWeight;

        internal override long Amount(ScoredPull pull)
        {
            long amount = 0;
            foreach (Pattern pattern in pull.Patterns)
            {
                amount += _pattern == null || pattern.Kind == _pattern ? _weight : 0;
            }

            return amount;
        }
    }

    /// <summary>Adds Weight for each pattern that lies fully in one row.</summary>
    public sealed class WeightPerPatternInRow : SealEffect
    {
        private readonly int _row;
        private readonly int _weight;

        /// <param name="row">Counts from 0 at the top.</param>
        public WeightPerPatternInRow(int row, int weight)
        {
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
                amount += inRow ? _weight : 0;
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

    /// <summary>Multiplies one pull of the day.</summary>
    public sealed class TimesOnPull : SealEffect
    {
        private readonly int _pull;
        private readonly int _thousandths;

        /// <param name="pull">1 for the first pull of the day.</param>
        public TimesOnPull(int pull, int thousandths)
        {
            _pull = pull;
            _thousandths = thousandths;
        }

        internal override ScorePass Pass => ScorePass.Multiply;

        internal override long Amount(ScoredPull pull) => pull.Number == _pull ? _thousandths : TimesOne;
    }
}
