#nullable enable
using Halt.Core.Serialization;

namespace Halt.Core.Board
{
    /// <summary>What a cell shows when the Board is scored.</summary>
    public readonly struct CellFlap
    {
        public CellFlap(Flap? flap, bool isPinned)
        {
            Flap = flap;
            IsPinned = isPinned;
        }

        /// <summary>The suit and value that count. Null when the cell is empty.</summary>
        public Flap? Flap { get; }

        /// <summary>True for Evidence, false for a flap from the pool.</summary>
        public bool IsPinned { get; }

        /// <summary>The suit for patterns. Null for Soot and for an empty cell, which match nothing.</summary>
        internal Suit? MatchingSuit => Flap is { } flap && flap.Suit != Suit.Soot ? flap.Suit : (Suit?)null;

        internal void Write(StateWriter writer)
        {
            writer.WriteBool(Flap.HasValue);
            Flap?.Write(writer);
            writer.WriteBool(IsPinned);
        }

        internal static CellFlap Read(StateReader reader)
        {
            Flap? flap = reader.ReadBool() ? Board.Flap.Read(reader) : (Flap?)null;
            return new CellFlap(flap, reader.ReadBool());
        }
    }
}
