#nullable enable
using System;
using System.Collections.Generic;

namespace Halt.Core.Board
{
    /// <summary>Works out what a board is worth. See Master 6.4. Uses no luck and changes nothing.</summary>
    public static class Scoring
    {
        /// <param name="board">All 15 cells, row by row.</param>
        public static ScoreSheet Score(IReadOnlyList<CellFlap> board, BoardRules rules)
        {
            if (board.Count != BoardGrid.Cells)
            {
                throw new ArgumentException("A board has " + BoardGrid.Cells + " cells.", nameof(board));
            }

            var tally = new Tally();
            List<Pattern> patterns = PatternFinder.Find(board);
            if (patterns.Count == 0)
            {
                AddHighestFlap(board, tally);
            }

            foreach (Pattern pattern in patterns)
            {
                PatternValue value = rules.ValueOf(pattern.Kind);
                tally.Add(ScoreStepKind.Pattern, pattern.Kind, pattern.Cells, value.Proof, value.Weight);
                foreach (int cell in pattern.Cells)
                {
                    tally.Add(ScoreStepKind.Flap, pattern.Kind, new[] { cell }, board[cell].Flap!.Value.Value, 0);
                }
            }

            return new ScoreSheet(tally.Steps.AsReadOnly());
        }

        private static void AddHighestFlap(IReadOnlyList<CellFlap> board, Tally tally)
        {
            int highest = 0;
            int[] at = Array.Empty<int>();
            for (int cell = 0; cell < board.Count; cell++)
            {
                if (board[cell].Flap is { } flap && flap.Value > highest)
                {
                    highest = flap.Value;
                    at = new[] { cell };
                }
            }

            tally.Add(ScoreStepKind.HighestFlap, null, at, highest, 1);
        }

        private sealed class Tally
        {
            private long _proof;
            private long _weight;

            public List<ScoreStep> Steps { get; } = new List<ScoreStep>();

            public void Add(ScoreStepKind kind, PatternKind? pattern, IReadOnlyList<int> cells, int proof, int weight)
            {
                _proof += proof;
                _weight += weight;
                Steps.Add(new ScoreStep(kind, pattern, cells, proof, weight, _proof, _weight));
            }
        }
    }
}
