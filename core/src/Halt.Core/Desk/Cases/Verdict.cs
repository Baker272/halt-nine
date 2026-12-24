#nullable enable
namespace Halt.Core.Desk.Cases
{
    /// <summary>The five stamps. Stored in saves. Never reuse or renumber one.</summary>
    public enum Verdict : byte
    {
        Pass = 1,
        Refuse = 2,
        Detain = 3,

        /// <summary>Right for the same people as Pass, but they stay in town.</summary>
        Settle = 4,

        /// <summary>For Hollows only. Doing it to a human is the worst mistake there is.</summary>
        Seal = 5,
    }
}
