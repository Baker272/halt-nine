#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Halt.Core.Desk.Cases;
using Halt.Core.Desk.Facts;

namespace Halt.Bots.Solver
{
    /// <summary>
    /// Compares how far honest bags and those of careful smugglers lean from the expected value. If
    /// the two did not look alike, a small difference below the allowance would give smugglers away.
    /// Bags of different models lean differently, so each is compared only with its own kind.
    /// </summary>
    public sealed class LeanSpread
    {
        /// <summary>
        /// The two-sample Kolmogorov-Smirnov factor for 1 in 1,000. A larger gap than this gives is not luck.
        /// </summary>
        private const double LuckFactor = 1.95;

        private LeanSpread(string bagModelId, double shareOfHonest, double shareOfCareful, int honest, int careful, IReadOnlyList<Row> rows)
        {
            BagModelId = bagModelId;
            ShareOfHonest = shareOfHonest;
            ShareOfCareful = shareOfCareful;
            Honest = honest;
            Careful = careful;
            Rows = rows;
        }

        public string BagModelId { get; }

        /// <summary>From 0 to 1: how many of all honest people carry this bag.</summary>
        public double ShareOfHonest { get; }

        /// <summary>The same for all careful smugglers.</summary>
        public double ShareOfCareful { get; }

        public int Honest { get; }

        public int Careful { get; }

        /// <summary>One for each direction. Empty when nobody careful carries this bag.</summary>
        public IReadOnlyList<Row> Rows { get; }

        /// <summary>The largest gap that two equal groups of this size still show by chance.</summary>
        public double GapFromLuck => LuckFactor * Math.Sqrt((1.0 / Honest) + (1.0 / Careful));

        /// <returns>One for each bag model.</returns>
        /// <param name="cases">Played by a solver that weighs and opens every bag and takes every plate.</param>
        public static IReadOnlyList<LeanSpread> Of(IReadOnlyList<SolvedCase> cases)
        {
            List<SolvedCase> allHonest = cases.Where(c => c.Lean != null && c.Result.Type != PassengerType.Smuggler).ToList();
            List<SolvedCase> allCareful = cases.Where(c => c.Lean != null && IsCareful(c)).ToList();
            return allHonest.Concat(allCareful).Select(c => c.BagModelId).Distinct().OrderBy(id => id, StringComparer.Ordinal).Select(Compare).ToList();

            LeanSpread Compare(string bag)
            {
                List<LeanReading> honest = allHonest.Where(c => c.BagModelId == bag).Select(c => c.Lean!).ToList();
                List<LeanReading> careful = allCareful.Where(c => c.BagModelId == bag).Select(c => c.Lean!).ToList();
                Row[] rows = honest.Count == 0 || careful.Count == 0
                    ? Array.Empty<Row>()
                    : new[] { Look("to the right", r => r.Side), Look("to the back", r => r.Depth) };
                return new LeanSpread(
                    bag, (double)honest.Count / allHonest.Count, (double)careful.Count / allCareful.Count, honest.Count, careful.Count, rows);

                Row Look(string name, Func<LeanReading, int> off) => new Row(name, honest.Select(off).ToList(), careful.Select(off).ToList());
            }
        }

        /// <summary>Hides something, and the scale says nothing about it.</summary>
        private static bool IsCareful(SolvedCase solved) =>
            solved.Result.Tells.Any(t => t.Kind == TellKind.SomethingHidden) &&
            solved.Result.Tells.All(t => t.Fact.Ref.Source != FactSource.Scale);

        public sealed class Row
        {
            internal Row(string name, List<int> honest, List<int> careful)
            {
                Name = name;
                HonestAverage = honest.Average();
                CarefulAverage = careful.Average();
                Gap = LargestGap(honest, careful);
            }

            public string Name { get; }

            public double HonestAverage { get; }

            public double CarefulAverage { get; }

            /// <summary>From 0 to 1: over all limits, the largest difference between the shares of the two groups below it.</summary>
            public double Gap { get; }

            private static double LargestGap(List<int> a, List<int> b)
            {
                a.Sort();
                b.Sort();
                double largest = 0;
                int fromA = 0;
                int fromB = 0;
                foreach (int limit in a.Concat(b).Distinct().OrderBy(n => n))
                {
                    while (fromA < a.Count && a[fromA] <= limit)
                    {
                        fromA++;
                    }

                    while (fromB < b.Count && b[fromB] <= limit)
                    {
                        fromB++;
                    }

                    largest = Math.Max(largest, Math.Abs(((double)fromA / a.Count) - ((double)fromB / b.Count)));
                }

                return largest;
            }
        }
    }
}
