#nullable enable
using System;
using System.Collections.Generic;

namespace Halt.Core.Board
{
    /// <summary>Works out what a board is worth. See Master 6.4. Uses no luck and changes nothing.</summary>
    public static class Scoring
    {
        /// <summary>One list for each cell, so that a step for a single flap needs no new one.</summary>
        private static readonly int[][] SingleCells = BuildSingleCells();

        /// <param name="board">All 15 cells, row by row.</param>
        /// <param name="rack">The seals from left to right. They only act when there is a pattern.</param>
        public static ScoreSheet Score(IReadOnlyList<CellFlap> board, IReadOnlyList<SealDefinition> rack, ScoreContext context)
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
                return tally.ToSheet();
            }

            foreach (Pattern pattern in patterns)
            {
                PatternValue value = context.Rules.ValueOf(pattern.Kind);
                tally.Add(ScoreStepKind.Pattern, pattern.Kind, null, pattern.Cells, value.Proof, value.Weight);
                foreach (int cell in pattern.Cells)
                {
                    tally.Add(ScoreStepKind.Flap, pattern.Kind, null, SingleCells[cell], board[cell].Flap!.Value.Value, 0);
                }
            }

            var pull = new ScoredPull(board, patterns, context.Pull);
            AddSeals(ScorePass.AddProof, rack, pull, tally);
            AddSeals(ScorePass.AddWeight, rack, pull, tally);
            AddSeals(ScorePass.Multiply, rack, pull, tally);
            return tally.ToSheet();
        }

        private static int[][] BuildSingleCells()
        {
            var cells = new int[BoardGrid.Cells][];
            for (int cell = 0; cell < cells.Length; cell++)
            {
                cells[cell] = new[] { cell };
            }

            return cells;
        }

        private static void AddSeals(ScorePass pass, IReadOnlyList<SealDefinition> rack, ScoredPull pull, Tally tally)
        {
            foreach (SealDefinition seal in rack)
            {
                foreach (SealEffect effect in seal.Effects)
                {
                    if (effect.Pass != pass)
                    {
                        continue;
                    }

                    long amount = effect.Amount(pull);
                    if (pass == ScorePass.Multiply)
                    {
                        if (amount != SealEffect.TimesOne)
                        {
                            tally.Multiply(seal.Id, amount);
                        }
                    }
                    else if (amount != 0)
                    {
                        bool isProof = pass == ScorePass.AddProof;
                        tally.Add(ScoreStepKind.Seal, null, seal.Id, Array.Empty<int>(), isProof ? amount : 0, isProof ? 0 : amount);
                    }
                }
            }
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
                    at = SingleCells[cell];
                }
            }

            tally.Add(ScoreStepKind.HighestFlap, null, null, at, highest, 1);
        }

        private sealed class Tally
        {
            private readonly List<ScoreStep> _steps = new List<ScoreStep>();
            private long _proof;
            private long _weight;
            private Score _total;

            public void Add(ScoreStepKind kind, PatternKind? pattern, string? sealId, IReadOnlyList<int> cells, long proof, long weight)
            {
                _proof += proof;
                _weight += weight;
                _total = Board.Score.Of(_proof, _weight);
                _steps.Add(new ScoreStep(kind, pattern, sealId, cells, proof, weight, SealEffect.TimesOne, _proof, _weight, _total));
            }

            /// <summary>Nothing may be added after this.</summary>
            public void Multiply(string sealId, long thousandths)
            {
                _total = _total.Times(thousandths);
                _steps.Add(new ScoreStep(
                    ScoreStepKind.Multiplier, null, sealId, Array.Empty<int>(), 0, 0, thousandths, _proof, _weight, _total));
            }

            public ScoreSheet ToSheet() => new ScoreSheet(_steps.AsReadOnly());
        }
    }
}
