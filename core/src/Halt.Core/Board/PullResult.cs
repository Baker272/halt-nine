#nullable enable
using System.Collections.Generic;
using Halt.Core.Serialization;

namespace Halt.Core.Board
{
    /// <summary>A scored pull, kept for the rest of the day so that its maths can always be looked up.</summary>
    public sealed class PullResult
    {
        // The scoring sheet alone needs its step count and one step.
        internal const int SmallestSize = 2 * BoardGrid.Cells;

        internal PullResult(IReadOnlyList<CellFlap> cells, ScoreSheet sheet)
        {
            Cells = cells;
            Sheet = sheet;
        }

        /// <summary>The board as it was scored.</summary>
        public IReadOnlyList<CellFlap> Cells { get; }

        public ScoreSheet Sheet { get; }

        internal void Write(StateWriter writer)
        {
            foreach (CellFlap cell in Cells)
            {
                cell.Write(writer);
            }

            Sheet.Write(writer);
        }

        internal static PullResult Read(StateReader reader)
        {
            var cells = new CellFlap[BoardGrid.Cells];
            for (int i = 0; i < cells.Length; i++)
            {
                cells[i] = CellFlap.Read(reader);
            }

            return new PullResult(cells, ScoreSheet.Read(reader));
        }
    }
}
