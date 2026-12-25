#nullable enable
using System.Collections.Generic;
using Halt.Core.Desk.Cases;
using Halt.Core.Serialization;

namespace Halt.Core.Board
{
    /// <summary>A scored pull, kept for the rest of the day so that its maths can always be looked up.</summary>
    public sealed class PullResult
    {
        // The scoring sheet alone needs its step count and one step.
        internal const int SmallestSize = (2 + sizeof(int)) * BoardGrid.Cells;

        /// <summary>For a cell without Evidence, and for Evidence that no case of today earned.</summary>
        internal const int NotEarned = -1;

        internal PullResult(IReadOnlyList<CellFlap> cells, IReadOnlyList<int> earned, ScoreSheet sheet)
        {
            Cells = cells;
            Earned = earned;
            Sheet = sheet;
        }

        /// <summary>The board as it was scored.</summary>
        public IReadOnlyList<CellFlap> Cells { get; }

        /// <summary>For each cell, which of the flaps of <see cref="EarnedToday"/> was pinned there, or <see cref="NotEarned"/>.</summary>
        internal IReadOnlyList<int> Earned { get; }

        public ScoreSheet Sheet { get; }

        /// <summary>Every flap of Evidence that the closed cases paid, in the order they came.</summary>
        internal static List<(CaseResult From, Flap Flap)> EarnedToday(IReadOnlyList<CaseResult> cases)
        {
            var earned = new List<(CaseResult, Flap)>();
            foreach (CaseResult result in cases)
            {
                foreach (Flap flap in result.Flaps)
                {
                    if (flap.Suit != Suit.Soot)
                    {
                        earned.Add((result, flap));
                    }
                }
            }

            return earned;
        }

        internal void Write(StateWriter writer)
        {
            foreach (CellFlap cell in Cells)
            {
                cell.Write(writer);
            }

            foreach (int earned in Earned)
            {
                writer.WriteInt(earned);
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

            var earned = new int[BoardGrid.Cells];
            for (int i = 0; i < earned.Length; i++)
            {
                earned[i] = reader.ReadInt();
                if (earned[i] < NotEarned)
                {
                    throw new DataFormatException("A scored cell holds Evidence that does not exist.");
                }
            }

            return new PullResult(cells, earned, ScoreSheet.Read(reader));
        }
    }
}
