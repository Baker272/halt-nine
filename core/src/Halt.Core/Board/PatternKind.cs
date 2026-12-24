#nullable enable
namespace Halt.Core.Board
{
    /// <summary>The shapes that score. See Master 6.3. Stored in saves. Never reuse or renumber one.</summary>
    public enum PatternKind : byte
    {
        /// <summary>Exactly 3 of a suit side by side.</summary>
        Trio = 1,

        /// <summary>Exactly 4 of a suit side by side.</summary>
        Quad = 2,

        /// <summary>A full row of one suit.</summary>
        ThroughLine = 3,

        /// <summary>A full column of one suit.</summary>
        Stack = 4,

        /// <summary>3 of a suit on a diagonal, in either direction.</summary>
        Slant = 5,

        /// <summary>A row with all five suits.</summary>
        CleanSheet = 6,

        /// <summary>A plus shape of 5 of a suit.</summary>
        Crossing = 7,
    }
}
