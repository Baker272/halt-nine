#nullable enable
using System.Collections.Generic;
using Halt.Core.Desk.Cases;

namespace Halt.Bots.Solver
{
    /// <summary>What the solver did with one passenger, next to how the game ended the case.</summary>
    public sealed class SolvedCase
    {
        internal SolvedCase(int day, string bagModelId, IReadOnlyList<Finding> findings, IReadOnlyList<Finding> cited, int checks, int spent, Verdict stamp, CaseResult result, BagReading? bag)
        {
            Day = day;
            BagModelId = bagModelId;
            Findings = findings;
            Cited = cited;
            Checks = checks;
            Spent = spent;
            Stamp = stamp;
            Result = result;
            Bag = bag;
        }

        public int Day { get; }

        public string BagModelId { get; }

        /// <summary>Everything the solver held against them when it stamped.</summary>
        public IReadOnlyList<Finding> Findings { get; }

        public IReadOnlyList<Finding> Cited { get; }

        /// <summary>How many of papers, bag and story it looked at, 0 to 3.</summary>
        public int Checks { get; }

        /// <summary>Pressure, with the call.</summary>
        public int Spent { get; }

        public Verdict Stamp { get; }

        /// <summary>The game's side. The solver sees it only once the case is closed, like a player.</summary>
        public CaseResult Result { get; }

        /// <summary>Null when the bag was not both weighed and opened.</summary>
        public BagReading? Bag { get; }
    }
}
