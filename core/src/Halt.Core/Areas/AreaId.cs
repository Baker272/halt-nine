#nullable enable
namespace Halt.Core.Areas
{
    /// <summary>
    /// Stored in saves. Each area owns the command numbers from its value x 100 up to the next
    /// hundred. Never reuse or renumber one.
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
    }
}
