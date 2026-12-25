#nullable enable
using System.Collections.Generic;
using Halt.Core.Events;

namespace Halt.Core.Board
{
    public sealed class BoardOpened : GameEvent
    {
        public BoardOpened(long duty)
        {
            Duty = duty;
        }

        public long Duty { get; }
    }

    public sealed class EvidencePinned : GameEvent
    {
        public EvidencePinned(int cell, Flap flap)
        {
            Cell = cell;
            Flap = flap;
        }

        public int Cell { get; }

        /// <summary>As filed, so with the suit that was chosen and the bonus for the true one.</summary>
        public Flap Flap { get; }
    }

    public sealed class EvidenceUnpinned : GameEvent
    {
        public EvidenceUnpinned(int cell)
        {
            Cell = cell;
        }

        public int Cell { get; }
    }

    /// <summary>Some cells turned over, by the lever or by a re-flip.</summary>
    public sealed class FlapsFlipped : GameEvent
    {
        public FlapsFlipped(int pull, int reflip, IReadOnlyList<int> cells, IReadOnlyList<Flap?> flaps, int cost, int pressureLeft)
        {
            Pull = pull;
            Reflip = reflip;
            Cells = cells;
            Flaps = flaps;
            Cost = cost;
            PressureLeft = pressureLeft;
        }

        /// <summary>1 for the first pull of the day.</summary>
        public int Pull { get; }

        /// <summary>0 for the lever, then 1 for the first re-flip.</summary>
        public int Reflip { get; }

        /// <summary>The cells that turned over, in rising order.</summary>
        public IReadOnlyList<int> Cells { get; }

        /// <summary>What each of those cells shows now. Null when the pool had no flap left for it.</summary>
        public IReadOnlyList<Flap?> Flaps { get; }

        /// <summary>The Pressure this re-flip used. 0 for the lever and for a free one.</summary>
        public int Cost { get; }

        public int PressureLeft { get; }
    }

    public sealed class LockChanged : GameEvent
    {
        public LockChanged(int cell, bool locked)
        {
            Cell = cell;
            Locked = locked;
        }

        public int Cell { get; }

        public bool Locked { get; }
    }

    public sealed class PullScored : GameEvent
    {
        public PullScored(int pull, PullResult result, Score total, long duty)
        {
            Pull = pull;
            Result = result;
            Total = total;
            Duty = duty;
        }

        /// <summary>1 for the first pull of the day.</summary>
        public int Pull { get; }

        public PullResult Result { get; }

        /// <summary>Today's pulls together.</summary>
        public Score Total { get; }

        public long Duty { get; }
    }

    /// <summary>There are no more pulls today.</summary>
    public sealed class BoardClosed : GameEvent
    {
        public BoardClosed(bool dutyMet)
        {
            DutyMet = dutyMet;
        }

        public bool DutyMet { get; }
    }

    public sealed class EvidenceFiled : GameEvent
    {
        public EvidenceFiled(Flap flap)
        {
            Flap = flap;
        }

        /// <summary>The flap that is now in the pool.</summary>
        public Flap Flap { get; }
    }

    public sealed class SealTaken : GameEvent
    {
        public SealTaken(string sealId)
        {
            SealId = sealId;
        }

        public string SealId { get; }
    }

    /// <summary>The Evidence that was neither pinned nor filed has left the desk for good.</summary>
    public sealed class EvidenceArchived : GameEvent
    {
        public EvidenceArchived(int count)
        {
            Count = count;
        }

        public int Count { get; }
    }
}
