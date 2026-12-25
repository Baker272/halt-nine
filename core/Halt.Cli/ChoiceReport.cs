#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Halt.Bots.Board;
using Halt.Bots.Solver;
using Halt.Core;
using Halt.Core.Board;
using Halt.Core.Commands;
using Halt.Core.Desk;
using Halt.Core.Flow;
using Halt.Core.Rules;

namespace Halt.Cli
{
    /// <summary>
    /// Lets different players play the same first six days and prints how many Duties each meets, as
    /// Markdown. When every sensible player does equally well, the game asks no question.
    /// </summary>
    internal static class ChoiceReport
    {
        private const int Days = 6;

        /// <param name="rules">The rules to play by.</param>
        /// <param name="runs">How many runs each player gets.</param>
        /// <param name="firstSeed">The seed of the first run. Check a setting on seeds that it was not tuned on.</param>
        /// <param name="isFirstRun">Plays a player's very first run, with the cast of its first day.</param>
        public static void Print(GameRules rules, int runs, int firstSeed, bool isFirstRun)
        {
            var catalogue = new Catalogue(rules);
            Func<ulong, BoardBot> careful = seed => new CarefulBot(seed, rules);
            (string Name, IDeskPlayer Player)[] desks =
            {
                ("Thorough: every tool on everyone", new CaseSolver(catalogue, Care.Thorough)),
                ("Never looks in a bag", Plan(new BagPlan(BagPlan.Never))),
                ("Weighs and opens everyone who looks clean", Plan(new BagPlan(0, usesTally: false))),
                ("The same while the tally has bags (search only)", Plan(new BagPlan(0))),
                ("Search, and weighs who is caught", Plan(new BagPlan(0, 0))),
                ("Hunt: search, weigh and X-ray who is caught", Plan(new BagPlan(0, 0, 0))),
                ("Hunt from every second with a bag", Plan(new BagPlan(0, 0.5, 0.5))),
                ("Hunt only when it has to be them", Plan(new BagPlan(0, 1, 1))),
                ("Hunt, and stops once every count is zero", Leaves(desk => Left(desk) == 0)),
                ("Hunt, but calls only the first half", Leaves(desk => 2 * desk.PassengersCalled >= desk.PassengersOnTrain)),
                ("Hunt, but stops while one count is left", Leaves(desk => Left(desk) <= 1)),
                ("Hunt, but stops once no bag is left", Leaves(desk => desk.Tally!.Rows.Single(r => r.Suit == Suit.Goods).Left == 0)),
                ("Hunt, but never calls the last one", Leaves(desk => desk.PassengersCalled == desk.PassengersOnTrain - 1)),
                ("Calls nobody", Leaves(desk => true)),
                ("Solver: looks until it is sure", new CaseSolver(catalogue, Care.WithTally)),
            };

            Console.WriteLine("Share of Duties met on the same " + runs + (isFirstRun ? " first runs" : " runs") + " of " + Days + " days from seed " + firstSeed + " on, with a seal every Dawn. \"Behind\" compares run by run, with one standard error.");
            Console.WriteLine("\n### At the desk, with the careful bot at the Board\n");
            List<(string Name, IDeskPlayer Player, Day[][] Days)> played = desks.Select(d => (d.Name, d.Player, PlayAll(d.Player, careful))).ToList();
            (_, IDeskPlayer best, Day[][] bestDays) = played.OrderByDescending(p => Met(p.Days)).First();
            Table(played.Select(p => (p.Name, p.Days)).ToList(), bestDays);

            Console.WriteLine("\n### At the Board, with the best of these at the desk\n");
            Table(
                new List<(string, Day[][])>
                {
                    ("Careful", bestDays),
                    ("One line: most Evidence side by side, locks what scores", PlayAll(best, seed => new CasualBot(seed))),
                    ("One line: all as Paper in the top row", PlayAll(best, seed => new OneLineBot(seed, rules, Suit.Paper))),
                },
                bestDays);

            IDeskPlayer Plan(BagPlan plan) => new CaseSolver(catalogue, Care.WithTally, plan: plan);

            IDeskPlayer Leaves(Func<DeskView, bool> stops) => new EarlyLeaver(new CaseSolver(catalogue, Care.WithTally, plan: new BagPlan(0, 0, 0)), stops);

            static int Left(DeskView desk) => desk.Tally!.Rows.Sum(r => r.Left);

            Day[][] PlayAll(IDeskPlayer desk, Func<ulong, BoardBot> board) =>
                Enumerable.Range(firstSeed, runs).AsParallel().AsOrdered().Select(seed => Play((ulong)seed, desk, board((ulong)seed))).ToArray();

            Day[] Play(ulong seed, IDeskPlayer desk, BoardBot board)
            {
                Simulation run = Simulation.StartRun(seed, rules, new RunOptions(isFirstRun));
                var days = new Day[Days];
                for (int day = 0; day < Days; day++)
                {
                    int offered = run.Observe().Board.Offer.Count;
                    if (offered > 0)
                    {
                        run.Execute(new TakeSeal((int)((seed + (ulong)day) % (ulong)offered)));
                    }

                    run.Execute(new OpenPlatform());
                    IReadOnlyList<SolvedCase> cases = desk.PlayTrain(run);
                    run.Execute(new SendTrain());
                    int pressure = run.Observe().Board.Pressure;
                    board.Play(run);
                    days[day] = new Day(cases, run.Observe().Board, pressure, rules);
                    run.Execute(new LeaveBoard());
                    run.Execute(new EndDay());
                }

                return days;
            }
        }

        private static void Table(List<(string Name, Day[][] Days)> rows, Day[][] best)
        {
            Console.WriteLine("| Player | " + string.Join(" | ", Enumerable.Range(1, Days).Select(d => "Day " + d)) +
                " | All | Behind | Tools for each passenger | Exhibits a day | Evidence a day | Wrong stamps | Pressure into re-flips | Unused |");
            Console.WriteLine("|---|" + string.Concat(Enumerable.Repeat("---|", Days + 8)));
            foreach ((string name, Day[][] days) in rows)
            {
                List<Day> all = days.SelectMany(d => d).ToList();
                double[] behind = days.Select((run, i) => 100 * (MetIn(best[i]) - MetIn(run))).ToArray();
                double mean = behind.Average();
                double error = Math.Sqrt(behind.Sum(b => (b - mean) * (b - mean)) / (behind.Length - 1) / behind.Length);
                Console.WriteLine("| " + string.Join(" | ", new[] { name }
                    .Concat(Enumerable.Range(0, Days).Select(d => Text(100 * days.Average(run => run[d].IsMet ? 1.0 : 0), "0")))
                    .Concat(new[]
                    {
                        Text(100 * Met(days), "0.0"),
                        days == best ? "best" : Text(mean, "0.0") + " (" + Text(error, "0.0") + ")",
                        Text((double)all.Sum(d => d.ToolPressure) / Math.Max(1, all.Sum(d => d.Passengers)), "0.0"),
                        Text(all.Average(d => d.Exhibits), "0.00"),
                        Text(all.Average(d => d.Evidence), "0.0"),
                        Text(100.0 * all.Sum(d => d.WrongStamps) / Math.Max(1, all.Sum(d => d.Passengers)), "0.0") + "%",
                        Text(all.Average(d => d.PressureIntoReflips), "0"),
                        Text(all.Average(d => d.PressureUnused), "0"),
                    })) + " |");
            }
        }

        private static double Met(Day[][] days) => days.Average(MetIn);

        private static double MetIn(Day[] run) => run.Average(d => d.IsMet ? 1.0 : 0);

        private static string Text(double number, string format) => number.ToString(format, CultureInfo.InvariantCulture);

        /// <summary>What one day came to.</summary>
        private sealed class Day
        {
            public Day(IReadOnlyList<SolvedCase> cases, BoardView board, int pressureAtTheBoard, GameRules rules)
            {
                IsMet = board.DutyMet;
                Passengers = cases.Count;
                ToolPressure = cases.Sum(c => c.Spent - rules.Desk.Costs.Call);
                Exhibits = cases.Count(c => Exhibit.PinsFor(c.Result, rules.Board) > 0);
                Evidence = cases.Sum(c => c.Result.Flaps.Count(f => f.Suit != Suit.Soot));
                WrongStamps = cases.Count(c => !c.Result.WasRight);
                PressureUnused = board.Pressure;
                PressureIntoReflips = pressureAtTheBoard - board.Pressure;
            }

            public bool IsMet { get; }

            public int Passengers { get; }

            public int ToolPressure { get; }

            public int Exhibits { get; }

            public int Evidence { get; }

            public int WrongStamps { get; }

            public int PressureUnused { get; }

            public int PressureIntoReflips { get; }
        }
    }
}
