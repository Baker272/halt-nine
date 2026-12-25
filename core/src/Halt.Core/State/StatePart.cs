#nullable enable
namespace Halt.Core.State
{
    /// <summary>
    /// The parts of a saved run, numbered in the hundreds of the area that owns them. An area with
    /// two state classes has two parts. Stored in saves, so never reuse or renumber one.
    /// </summary>
    internal enum StatePart : ushort
    {
        Flow = 101,
        Options = 102,
        Desk = 201,
        Flaps = 301,
        Board = 302,

        /// <summary>Only in runs that debug commands may change. A game without them refuses such a run.</summary>
        Debug = 9001,
    }
}
