#nullable enable
namespace Halt.Core.Areas
{
    /// <summary>
    /// Each area owns the numbers from its value x 100 up to the next hundred, for its commands,
    /// rolls and parts of the state. Those are stored in saves. Never reuse or renumber one.
    /// </summary>
    internal enum AreaId : ushort
    {
        Flow = 1,
        Desk = 2,
        Board = 3,
        Economy = 4,
        Town = 5,
        Night = 6,
        Meta = 7,

        /// <summary>Only in test builds. The number stays taken in all others.</summary>
        Debug = 90,
    }
}
