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
        public const ushort LayoutVersion = 3;

        public BoardStage Stage { get; set; }

        /// <summary>The ids of the player's seals, from left to right.</summary>
        public List<string> Rack { get; } = new List<string>();

        /// <summary>The ids of the seals to choose from. Empty unless it is Dawn and none has been taken.</summary>
        public List<string> Offer { get; } = new List<string>();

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
            WriteIds(writer, Rack);
            WriteIds(writer, Offer);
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
            };
            ReadIds(reader, state.Rack);
            ReadIds(reader, state.Offer);
            state.Duty = reader.ReadLong();
            state.ReflipsUsed = reader.ReadInt();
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

        private static void WriteIds(StateWriter writer, List<string> ids)
        {
            writer.WriteInt(ids.Count);
            foreach (string id in ids)
            {
                writer.WriteString(id);
            }
        }

        private static void ReadIds(StateReader reader, List<string> ids)
        {
            int count = reader.ReadCount(sizeof(int));
            for (int i = 0; i < count; i++)
            {
                ids.Add(reader.ReadString());
            }
        }
    }
}
