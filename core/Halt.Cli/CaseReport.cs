#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Halt.Bots.Solver;
using Halt.Core.Board;
using Halt.Core.Desk.Cases;
using Halt.Core.Flow;
using Halt.Core.Rules;

namespace Halt.Cli
{
    /// <summary>Lets the solver play many cases and prints what it cost and where it and the game disagree, as Markdown.</summary>
    internal static class CaseReport
    {
        private const int MostShown = 10;

        /// <summary>The balance table plays this part of the cases for each of its rows.</summary>
        private const int BalanceShare = 5;

        /// <returns>False when any case breaks the Fairness Contract.</returns>
        public static bool Print(GameRules rules, int cases)
        {
            FairnessAudit audit = FairnessAudit.Run(rules, cases);
            PrintSummary(audit);
            PrintTypes(audit);
            PrintTells(audit);
            PrintBags(audit);
            PrintBalance(rules, cases / BalanceShare);
            PrintDisagreements(audit.Disagreements);
            return audit.Disagreements.Count == 0;
        }

        /// <summary>The same for the first day of first runs, which has a cast of its own.</summary>
        /// <returns>False when any case breaks the Fairness Contract.</returns>
        public static bool PrintFirstDays(GameRules rules, int days)
        {
            FairnessAudit audit = FairnessAudit.RunFirstDays(rules, days);
            PrintSummary(audit);
            PrintTypes(audit);
            PrintTells(audit);
            PrintDisagreements(audit.Disagreements);
            return audit.Disagreements.Count == 0;
        }

        private static void PrintSummary(FairnessAudit audit)
        {
            Console.WriteLine(audit.Sensible.Count + " cases. The solver stamped " + audit.Sensible.Count(c => c.Result.WasRight) +
                " right when it stopped as soon as it was sure, and " + audit.Thorough.Count(c => c.Result.WasRight) + " when it looked at everything.");
            Console.WriteLine();
        }

        private static void PrintTypes(FairnessAudit audit)
        {
            Console.WriteLine("| Passenger | Cases | Pressure to settle | Most | Cheapest tell | Most |");
            Console.WriteLine("|---|---|---|---|---|---|");
            foreach (IGrouping<PassengerType, SolvedCase> type in audit.Sensible.GroupBy(c => c.Result.Type).OrderBy(g => g.Key))
            {
                List<int> cheapest = audit.Thorough.Where(c => c.Result.Type == type.Key && c.Findings.Count > 0)
                    .Select(c => c.Findings.Min(f => f.Cost)).ToList();
                Console.WriteLine("| " + type.Key + " | " + type.Count() + " | " + Text(type.Average(c => c.Spent)) + " | " + type.Max(c => c.Spent) + " | " +
                    (cheapest.Count == 0 ? "none | none" : Text(cheapest.Average()) + " | " + cheapest.Max()) + " |");
            }

            Console.WriteLine();
        }

        private static void PrintTells(FairnessAudit audit)
        {
            Console.WriteLine("| Tell | Cases with it | Found when looking at everything | Cited when stopping early | Pressure it costs |");
            Console.WriteLine("|---|---|---|---|---|");
            foreach (TellKind kind in Enum.GetValues<TellKind>())
            {
                List<SolvedCase> with = audit.Thorough.Where(c => c.Result.Tells.Any(t => t.Kind == kind)).ToList();
                List<Finding> found = with.SelectMany(c => c.Findings.Where(f => c.Result.Tells.Any(t => t.Kind == kind && FairnessAudit.Proves(f, t))).Take(1)).ToList();
                int cited = audit.Sensible.Count(c => c.Result.Tells.Any(t => t.Kind == kind && t.WasFound));
                Console.WriteLine("| " + kind + " | " + with.Count + " | " + found.Count + " | " + cited + " | " +
                    (found.Count == 0 ? "none" : Text(found.Average(f => f.Cost))) + " |");
            }

            Console.WriteLine();
        }

        /// <summary>What the scale says about each kind of bag. A careful smuggler must not stand out.</summary>
        private static void PrintBags(FairnessAudit audit)
        {
            Console.WriteLine("| Bag | Share of honest people | Share of careful smugglers | In grams | Honest | Careful | Largest gap | Gap that luck allows |");
            Console.WriteLine("|---|---|---|---|---|---|---|---|");
            foreach (BagSpread bag in BagSpread.Of(audit.Thorough))
            {
                string start = "| " + bag.BagModelId + " | " + Text(100 * bag.ShareOfHonest) + "% | " + Text(100 * bag.ShareOfCareful) + "% | ";
                foreach (BagSpread.Row row in bag.Rows)
                {
                    Console.WriteLine(start + row.Name + " | " + Text(row.HonestAverage) + " | " + Text(row.CarefulAverage) + " | " +
                        Text(100 * row.Gap) + "% | " + Text(100 * bag.GapFromLuck) + "% |");
                }

                if (bag.Rows.Count == 0)
                {
                    Console.WriteLine(start + "nobody to compare | | | | |");
                }
            }

            Console.WriteLine();
        }

        /// <summary>What happens to a player with less Pressure, or one who never takes a plate of an ordinary bag.</summary>
        private static void PrintBalance(GameRules rules, int cases)
        {
            Console.WriteLine("| Player | Pressure for each passenger | Cases | Wrong stamps | Pressure used | Goods flaps a day | All flaps but Soot a day |");
            Console.WriteLine("|---|---|---|---|---|---|---|");
            int perRun = Enumerable.Range(1, RunLayout.Days).Sum(day => rules.Desk.PassengersOnDay(day));
            foreach (int pressure in new[] { 11, 10, 9, 8 })
            {
                Row("Sensible", Care.Sensible, pressure);
            }

            Row("Looks at everything", Care.Thorough, 11);
            Row("Never takes a plate of an ordinary bag", Care.WithoutPlates, 11);
            Console.WriteLine();

            void Row(string player, Care care, int pressure)
            {
                IReadOnlyList<SolvedCase> played = FairnessAudit.Play(rules, cases, care, pressure);
                double wrong = 100.0 * played.Count(c => !c.Result.WasRight) / played.Count;
                Console.WriteLine("| " + player + " | " + pressure + " | " + played.Count + " | " + Text(wrong) + "% | " + Text(played.Average(c => c.Spent)) +
                    " | " + Text(PerDay(f => f.Suit == Suit.Goods)) + " | " + Text(PerDay(f => f.Suit != Suit.Soot)) + " |");

                // Whole runs are played, so the cases are spread evenly over their days.
                double PerDay(Func<Flap, bool> counts) =>
                    (double)played.Sum(c => c.Result.Flaps.Count(counts)) / (played.Count / perRun * RunLayout.Days);
            }
        }

        private static void PrintDisagreements(IReadOnlyList<Disagreement> all)
        {
            Console.WriteLine(all.Count + " disagreements between the solver and the game.");
            foreach (IGrouping<int, Disagreement> point in all.GroupBy(d => d.Point).OrderBy(g => g.Key))
            {
                Console.WriteLine("Contract point " + point.Key + ": " + point.Count() + ". The first ones:");
                foreach (Disagreement one in point.Take(MostShown))
                {
                    Console.WriteLine("  " + one);
                }
            }
        }

        private static string Text(double number) => number.ToString("0.0", CultureInfo.InvariantCulture);
    }
}
