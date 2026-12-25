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
    /// <summary>Prints what the conductor's tally and the pay for a stamp do to different players, as Markdown.</summary>
    internal static class TallyReport
    {
        private const int Lessons = 4;
        private const int DutyDays = 3;

        /// <param name="rules">The rules to play by.</param>
        /// <param name="runs">How many runs.</param>
        /// <param name="isFirstDay">Plays only the first day of first runs, with its own cast.</param>
        public static void Print(GameRules rules, int runs, bool isFirstDay)
        {
            var options = new RunOptions(isFirstDay);
            int days = isFirstDay ? 1 : RunLayout.Days;
            var catalogue = new Catalogue(rules);
            (string Name, IDeskPlayer Player)[] players =
            {
                ("Solver without the tally", new CaseSolver(catalogue, Care.Sensible)),
                ("Solver that skips what is at zero", new CaseSolver(catalogue, Care.WithTally)),
                ("That solver, one claim a passenger", new CaseSolver(catalogue, Care.WithTally, mostCitations: 1)),
                ("That solver, no claims", new CaseSolver(catalogue, Care.WithTally, mostCitations: 0)),
                ("Reads papers and story, no tools", Guesser(Hints.Papers)),
                ("Reads papers and story, no tools, tally", Guesser(Hints.Papers | Hints.Tally)),
                ("Looks at nothing", Guesser(Hints.None)),
                ("Looks at nothing, tally", Guesser(Hints.Tally)),
                ("Looks at nothing, tally, random claims", Guesser(Hints.Tally, ClaimHabit.Random)),
                ("Looks at nothing, tally, likeliest claims", Guesser(Hints.Tally, ClaimHabit.BestOdds)),
                ("Looks at nothing, tally, likeliest claim only", Guesser(Hints.Tally, ClaimHabit.BestSingle)),
            };
            PrintDesk();

            IDeskPlayer Guesser(Hints hints, ClaimHabit claims = ClaimHabit.Honest) => new Guesser(rules, runs * Lessons, days, options, hints, claims);

            void PrintDesk()
            {
                Console.WriteLine("| At the desk | Cases | Wrong stamps | Checks for each passenger | Pressure for each passenger | Evidence a day | Coin in it | Its value | Beside the solver | Soot a day |");
                Console.WriteLine("|---|---|---|---|---|---|---|---|---|---|");
                double solver = 0;
                foreach ((string name, IDeskPlayer player) in players)
                {
                    List<SolvedCase> played = FairnessAudit.PlayRuns(rules, runs, days, options, player).SelectMany(r => r).ToList();
                    List<Flap> flaps = played.SelectMany(c => c.Result.Flaps).ToList();
                    double evidence = PerDay(flaps.Count(f => f.Suit != Suit.Soot));
                    solver = solver == 0 ? evidence : solver;
                    Console.WriteLine("| " + string.Join(" | ", name, played.Count, Text(100.0 * played.Count(c => !c.Result.WasRight) / played.Count) + "%",
                        Text(played.Average(c => c.Checks)), Text(played.Average(c => c.Spent)), Text(evidence), Text(PerDay(flaps.Count(f => f.Suit == Suit.Coin))), Text(PerDay(flaps.Sum(f => f.Value))),
                        Text(100 * evidence / solver) + "%", Text(PerDay(flaps.Count(f => f.Suit == Suit.Soot)))) + " |");
                }

                Console.WriteLine();

                double PerDay(int all) => (double)all / (runs * days);
            }
        }

        /// <summary>How often the first Duties are met with what different players bring from the desk.</summary>
        /// <param name="rules">The rules to play by.</param>
        /// <param name="runs">Real days in a row, so that Soot and Evidence that was not used come along.</param>
        /// <param name="isFirstRun">Starts with the first day of a first run, with its own cast.</param>
        public static void PrintDuties(GameRules rules, int runs, bool isFirstRun)
        {
            var options = new RunOptions(isFirstRun);
            var catalogue = new Catalogue(rules);
            (string Name, IDeskPlayer Player)[] players =
            {
                ("Two claims a passenger", new CaseSolver(catalogue, Care.WithTally)),
                ("One claim a passenger", new CaseSolver(catalogue, Care.WithTally, mostCitations: 1)),
                ("Right stamps without a claim", new CaseSolver(catalogue, Care.WithTally, mostCitations: 0)),
            };
            Console.WriteLine("Share of days on which the Duty is met, in " + runs + " runs without a seal. Each is good to about " +
                Text(100 / Math.Sqrt(runs)) + " points either way.");
            Console.WriteLine();
            Console.WriteLine("| At the desk | At the Board | " + string.Join(" | ", Enumerable.Range(1, DutyDays).Select(d => "Day " + d)) + " |");
            Console.WriteLine("|---|---|" + string.Concat(Enumerable.Repeat("---|", DutyDays)));
            foreach ((string name, IDeskPlayer player) in players)
            {
                foreach (bool isCasual in new[] { true, false })
                {
                    List<bool[]> met = Enumerable.Range(0, runs).AsParallel().Select(seed => Play((ulong)seed, player, isCasual)).ToList();
                    Console.WriteLine("| " + name + " | " + (isCasual ? "Casual" : "Careful") + " | " +
                        string.Join(" | ", Enumerable.Range(0, DutyDays).Select(d => Text(100.0 * met.Count(m => m[d]) / runs) + "%")) + " |");
                }
            }

            Console.WriteLine();

            bool[] Play(ulong seed, IDeskPlayer player, bool isCasual)
            {
                Simulation run = Simulation.StartRun(seed, rules, options);
                BoardBot bot = isCasual ? new CasualBot(seed) : (BoardBot)new CarefulBot(seed, rules);
                var met = new bool[DutyDays];
                for (int day = 0; day < DutyDays; day++)
                {
                    run.Execute(new OpenPlatform());
                    player.PlayTrain(run);
                    run.Execute(new SendTrain());
                    bot.Play(run);
                    met[day] = run.Observe().Board.DutyMet;
                    run.Execute(new LeaveBoard());
                    run.Execute(new EndDay());
                }

                return met;
            }
        }

        private static string Text(double number) => number.ToString("0.0", CultureInfo.InvariantCulture);
    }
}
