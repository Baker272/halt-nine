#nullable enable
using System.Collections.Generic;

namespace Halt.Core.Board
{
    /// <summary>Everything a seal can look at while a pull is scored. There is always at least one pattern.</summary>
    internal sealed class ScoredPull
    {
        private readonly IReadOnlyList<CellFlap> _board;

        public ScoredPull(IReadOnlyList<CellFlap> board, IReadOnlyList<Pattern> patterns, int number)
        {
            _board = board;
            Patterns = patterns;
            Number = number;
        }

        public IReadOnlyList<Pattern> Patterns { get; }

        /// <summary>1 for the first pull of the day.</summary>
        public int Number { get; }

        /// <summary>Every flap in every pattern. One that is in two patterns comes up twice.</summary>
        public IEnumerable<(Flap Flap, bool IsPinned)> ScoringFlaps()
        {
            foreach (Pattern pattern in Patterns)
            {
                foreach (int cell in pattern.Cells)
                {
                    yield return (_board[cell].Flap!.Value, _board[cell].IsPinned);
                }
            }
        }
    }
}
