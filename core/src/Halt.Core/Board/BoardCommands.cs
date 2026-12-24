#nullable enable
using Halt.Core.Commands;
using Halt.Core.Serialization;

namespace Halt.Core.Board
{
    /// <summary>Before a pull: files Evidence into a cell under any suit. The true suit is worth more.</summary>
    public sealed class Pin : Command
    {
        internal const ushort StoredNumber = 301;

        /// <param name="evidenceIndex">The place in <see cref="FlapsView.Evidence"/>.</param>
        public Pin(int evidenceIndex, int cell, Suit suit)
        {
            EvidenceIndex = evidenceIndex;
            Cell = cell;
            Suit = suit;
        }

        public int EvidenceIndex { get; }

        public int Cell { get; }

        public Suit Suit { get; }

        internal override ushort Number => StoredNumber;

        internal override void WriteFields(StateWriter writer)
        {
            writer.WriteInt(EvidenceIndex);
            writer.WriteInt(Cell);
            writer.WriteByte((byte)Suit);
        }
    }

    /// <summary>Before a pull: takes Evidence off the Board again.</summary>
    public sealed class Unpin : Command
    {
        internal const ushort StoredNumber = 302;

        public Unpin(int cell)
        {
            Cell = cell;
        }

        public int Cell { get; }

        internal override ushort Number => StoredNumber;

        internal override void WriteFields(StateWriter writer) => writer.WriteInt(Cell);
    }

    /// <summary>Starts a pull: fills every cell without a pin from the pool.</summary>
    public sealed class PullLever : Command
    {
        internal const ushort StoredNumber = 303;

        internal override ushort Number => StoredNumber;
    }

    /// <summary>Between flips: keeps a cell through the next re-flips, or lets it go.</summary>
    public sealed class SetLock : Command
    {
        internal const ushort StoredNumber = 304;

        public SetLock(int cell, bool locked)
        {
            Cell = cell;
            Locked = locked;
        }

        public int Cell { get; }

        public bool Locked { get; }

        internal override ushort Number => StoredNumber;

        internal override void WriteFields(StateWriter writer)
        {
            writer.WriteInt(Cell);
            writer.WriteBool(Locked);
        }
    }

    /// <summary>Flips every cell that is neither locked nor pinned.</summary>
    public sealed class Reflip : Command
    {
        internal const ushort StoredNumber = 305;

        internal override ushort Number => StoredNumber;
    }

    /// <summary>Ends the pull, adds its score to today's total and uses up the pinned Evidence.</summary>
    public sealed class ScoreBoard : Command
    {
        internal const ushort StoredNumber = 306;

        internal override ushort Number => StoredNumber;
    }

    /// <summary>When the Board has closed: puts one Evidence flap into the pool for good and ends the phase.</summary>
    public sealed class FileIntoPool : Command
    {
        internal const ushort StoredNumber = 307;

        /// <param name="evidenceIndex">The place in <see cref="FlapsView.Evidence"/>.</param>
        public FileIntoPool(int evidenceIndex)
        {
            EvidenceIndex = evidenceIndex;
        }

        public int EvidenceIndex { get; }

        internal override ushort Number => StoredNumber;

        internal override void WriteFields(StateWriter writer) => writer.WriteInt(EvidenceIndex);
    }

    /// <summary>When the Board has closed: ends the phase without filing anything.</summary>
    public sealed class LeaveBoard : Command
    {
        internal const ushort StoredNumber = 308;

        internal override ushort Number => StoredNumber;
    }

    /// <summary>At Dawn: takes one of the seals on offer and puts it at the right end of the rack.</summary>
    public sealed class TakeSeal : Command
    {
        internal const ushort StoredNumber = 309;

        /// <param name="index">The place in <see cref="BoardView.Offer"/>.</param>
        public TakeSeal(int index)
        {
            Index = index;
        }

        public int Index { get; }

        internal override ushort Number => StoredNumber;

        internal override void WriteFields(StateWriter writer) => writer.WriteInt(Index);
    }
}
