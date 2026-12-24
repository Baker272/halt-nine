#nullable enable
namespace Halt.Core.Flow
{
    /// <summary>Where in the day the run is. Stored in saves. Never reuse or renumber one.</summary>
    public enum Phase : ushort
    {
        Dawn = 1,
        Train = 2,
        Board = 3,
        Dusk = 4,
        Night = 5,
        DayOver = 6,
        RunOver = 7,
    }
}
