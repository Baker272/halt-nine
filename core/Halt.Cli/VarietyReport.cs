#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Halt.Core;
using Halt.Core.Board;
using Halt.Core.Commands;
using Halt.Core.Desk;
using Halt.Core.Desk.Cases;
using Halt.Core.Events;
using Halt.Core.Flow;
using Halt.Core.Rules;

namespace Halt.Cli
{
    /// <summary>
    /// Prints how often each tell appears and how many cases look alike, as Markdown. Nobody is
    /// inspected: every train leaves at once, and the game then says what was wrong with everyone.
    /// </summary>
    internal static class VarietyReport
    {
        private const int MostShown = 5;

        public static void Print(GameRules rules, int runs)
        {
            List<Case>[] all = Enumerable.Range(0, runs).AsParallel().AsOrdered().Select(seed => PlayRun((ulong)seed, rules)).ToArray();
            List<Case> cases = all.SelectMany(run => run).ToList();
            List<Case> guilty = cases.Where(c => c.IsGuilty).ToList();
            Console.WriteLine(runs + " full runs with " + cases.Count + " passengers. " + guilty.Count + " of them had something wrong.");
            Console.WriteLine();
            PrintTells(guilty);
            PrintCombinations(guilty);
            PrintRepeats(all);
        }

        private static void PrintTells(List<Case> guilty)
        {
            PassengerType[] types = guilty.Select(c => c.Result.Type).Distinct().OrderBy(t => t).ToArray();
            Console.WriteLine("| Tell | All with something wrong | " + string.Join(" | ", types) + " |");
            Console.WriteLine("|---|---|" + string.Concat(types.Select(_ => "---|")));
            foreach (TellKind kind in Enum.GetValues<TellKind>())
            {
                Console.WriteLine("| " + kind + " | " + ShareWith(guilty) + " | " +
                    string.Join(" | ", types.Select(type => ShareWith(guilty.Where(c => c.Result.Type == type).ToList()))) + " |");

                string ShareWith(List<Case> some) => Percent(some.Count(c => c.Result.Tells.Any(t => t.Kind == kind)), some.Count);
            }

            Console.WriteLine();
        }

        private static void PrintCombinations(List<Case> guilty)
        {
            List<IGrouping<string, Case>> combinations = guilty.GroupBy(c => c.Tells).OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal).ToList();
            Console.WriteLine(combinations.Count + " different combinations of tells. The most common ones:");
            Console.WriteLine();
            Console.WriteLine("| Combination | Share |");
            Console.WriteLine("|---|---|");
            foreach (IGrouping<string, Case> combination in combinations.Take(MostShown))
            {
                Console.WriteLine("| " + combination.Key + " | " + Percent(combination.Count(), guilty.Count) + " |");
            }

            Console.WriteLine();
        }

        private static void PrintRepeats(List<Case>[] runs)
        {
            Console.WriteLine("| Within one run, someone comes after another with | Share |");
            Console.WriteLine("|---|---|");
            Row("the same combination of tells", c => c.IsGuilty, c => c.Tells);
            Row("the same tells and the same forbidden goods", c => c.IsGuilty, c => c.Tells + c.Goods);
            Row("the same tells on the same day", c => c.IsGuilty, c => c.Day + c.Tells);
            Row("the same name", c => true, c => c.Result.Name);

            void Row(string what, Func<Case, bool> counts, Func<Case, string> look)
            {
                int total = 0;
                int repeats = 0;
                foreach (List<Case> run in runs)
                {
                    string[] looks = run.Where(counts).Select(look).ToArray();
                    total += looks.Length;
                    repeats += looks.Length - looks.Distinct().Count();
                }

                Console.WriteLine("| " + what + " | " + Percent(repeats, total) + " |");
            }
        }

        private static List<Case> PlayRun(ulong seed, GameRules rules)
        {
            var cases = new List<Case>();
            Simulation run = Simulation.StartRun(seed, rules);
            for (int day = 1; day <= RunLayout.Days; day++)
            {
                Do(new OpenPlatform());
                cases.AddRange(Do(new SendTrain()).OfType<TrainLeft>().Single().Unprocessed.Select(result => new Case(day, result)));
                while (run.Observe().Board.Stage == BoardStage.Pinning)
                {
                    Do(new PullLever());
                    Do(new ScoreBoard());
                }

                Do(new LeaveBoard());
                Do(new EndDay());
            }

            return cases;

            IReadOnlyList<GameEvent> Do(Command command)
            {
                CommandResult result = run.Execute(command);
                return result.Accepted ? result.Events : throw new InvalidOperationException(command.GetType().Name + " was refused: " + result.Rejection + ".");
            }
        }

        private static string Percent(int part, int whole) =>
            (whole == 0 ? 0 : 100.0 * part / whole).ToString("0.0", CultureInfo.InvariantCulture) + "%";

        private sealed class Case
        {
            public Case(int day, CaseResult result)
            {
                Day = day;
                Result = result;
                Tells = string.Join(", ", result.Tells.Select(t => t.Kind).Distinct());
                Goods = string.Join(",", result.Tells.Where(t => t.Kind == TellKind.ForbiddenGoods).Select(t => t.Fact.Value.Text));
            }

            public int Day { get; }

            public CaseResult Result { get; }

            public bool IsGuilty => Result.Type != PassengerType.Clean;

            /// <summary>The kinds of everything wrong, always in the same order.</summary>
            public string Tells { get; }

            public string Goods { get; }
        }
    }
}
