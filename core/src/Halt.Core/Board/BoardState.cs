#nullable enable
using System.Collections.Generic;
using Halt.Core.Serialization;

namespace Halt.Core.Board
{
    /// <summary>Today's pulls against the Duty. The flaps themselves are in the <see cref="FlapStock"/>.</summary>
    internal sealed class BoardState
    {
        /// <summary>
        /// Raise this whenever <see cref="Write"/> or <see cref="FlapStock.Write"/> changes, even
        /// when the size stays the same.
        /// </summary>
        public const ushort LayoutVersion = 2;

        public BoardStage Stage { get; set; }

        /// <summary>Fixed when the Board opens. 0 before that.</summary>
        public long Duty { get; set; }

        public int ReflipsUsed { get; set; }

        public BoardCell[] Cells { get; } = new BoardCell[BoardGrid.Cells];

        /// <summary>One per pull scored today.</summary>
        public List<PullResult> Results { get; } = new List<PullResult>();

        public Score Total
        {
            get
            {
                Score total = Score.Zero;
                foreach (PullResult result in Results)
                {
                    total += result.Sheet.Total;
                }

                return total;
            }
        }

        public bool DutyMet => Total.Value >= Duty;

        public int PinsUsed
        {
            get
            {
                int pins = 0;
                foreach (BoardCell cell in Cells)
                {
                    pins += cell.EvidenceIndex.HasValue ? 1 : 0;
                }

                return pins;
            }
        }

        public bool IsPinned(int evidenceIndex)
        {
            foreach (BoardCell cell in Cells)
            {
                if (cell.EvidenceIndex == evidenceIndex)
                {
                    return true;
                }
            }

            return false;
        }

        public CellFlap[] Show(FlapStock flaps, BoardRules rules)
        {
            var shown = new CellFlap[Cells.Length];
            for (int i = 0; i < shown.Length; i++)
            {
                shown[i] = Cells[i].Show(flaps, rules);
            }

            return shown;
        }

        public void ClearCells()
        {
            for (int i = 0; i < Cells.Length; i++)
            {
                Cells[i] = BoardCell.Empty;
            }
        }

        public void Write(StateWriter writer)
        {
            writer.WriteByte((byte)Stage);
            writer.WriteLong(Duty);
            writer.WriteInt(ReflipsUsed);
            foreach (BoardCell cell in Cells)
            {
                cell.Write(writer);
            }

            writer.WriteInt(Results.Count);
            foreach (PullResult result in Results)
            {
                result.Write(writer);
            }
        }

        public static BoardState Read(StateReader reader, FlapStock flaps)
        {
            var state = new BoardState
            {
                Stage = (BoardStage)reader.ReadByte(),
                Duty = reader.ReadLong(),
                ReflipsUsed = reader.ReadInt(),
            };
            if (state.Stage > BoardStage.Closed || state.Duty < 0 || state.ReflipsUsed < 0)
            {
                throw new DataFormatException("The Board has impossible numbers.");
            }

            var pool = new HashSet<int>();
            var evidence = new HashSet<int>();
            for (int i = 0; i < state.Cells.Length; i++)
            {
                BoardCell cell = BoardCell.Read(reader, flaps);
                if ((cell.PoolIndex is { } p && !pool.Add(p)) || (cell.EvidenceIndex is { } e && !evidence.Add(e)))
                {
                    throw new DataFormatException("One flap is in two cells.");
                }

                state.Cells[i] = cell;
            }

            int results = reader.ReadCount(PullResult.SmallestSize);
            for (int i = 0; i < results; i++)
            {
                state.Results.Add(PullResult.Read(reader));
            }

            return state;
        }
    }
}
