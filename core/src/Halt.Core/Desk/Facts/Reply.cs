#nullable enable
namespace Halt.Core.Desk.Facts
{
    /// <summary>How a passenger takes a question about two facts. Stored in saves. Never reuse or renumber one.</summary>
    public enum Reply : byte
    {
        /// <summary>The two facts say the same.</summary>
        NothingToExplain = 1,

        /// <summary>The two facts differ, and the rules allow it.</summary>
        GoodReason = 2,

        /// <summary>They have no answer. The clash is real.</summary>
        NoAnswer = 3,
    }
}
