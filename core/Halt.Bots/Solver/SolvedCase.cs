#nullable enable
using System.Collections.Generic;
using Halt.Core.Desk.Cases;

namespace Halt.Bots.Solver
{
    /// <summary>What the solver did with one passenger, next to how the game ended the case.</summary>
    public sealed class SolvedCase
    {
        internal SolvedCase(int day, IReadOnlyList<Finding> findings, IReadOnlyList<Finding> cited, int spent, Verdict stamp, CaseResult result)
        {
            Day = day;
            Findings = findings;
            Cited = cited;
            Spent = spent;
            Stamp = stamp;
            Result = result;
        }

        public int Day { get; }

        /// <summary>Everything the solver held against them when it stamped.</summary>
        public IReadOnlyList<Finding> Findings { get; }

        public IReadOnlyList<Finding> Cited { get; }

        /// <summary>Pressure, with the call.</summary>
        public int Spent { get; }

        public Verdict Stamp { get; }

        /// <summary>The game's side. The solver sees it only once the case is closed, like a player.</summary>
        public CaseResult Result { get; }
    }
}
