#nullable enable
namespace Halt.Core.Board
{
    /// <summary>What the player can do at the Board. Stored in saves. Never reuse or renumber one.</summary>
    public enum BoardStage : byte
    {
        /// <summary>The Board phase is not running.</summary>
        Idle = 0,

        /// <summary>Before a pull: pin Evidence, then pull the lever.</summary>
        Pinning = 1,

        /// <summary>After the lever: lock, re-flip and score.</summary>
        Flipping = 2,

        /// <summary>No more pulls: file one Evidence flap into the pool, or leave.</summary>
        Closed = 3,
    }
}
