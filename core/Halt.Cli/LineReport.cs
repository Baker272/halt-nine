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
using Halt.Core.Randomness;
using Halt.Core.Rules;

namespace Halt.Cli
{
    /// <summary>Prints how far one simple line gets at the Board, beside bots that think about it, as Markdown.</summary>
    internal static class LineReport
    {
        private const int Days = 6;

        /// <summary>Practice pulls for each seal on offer.</summary>
        private const int Tries = 16;

        /// <summary>The careful bot takes about a hundred times as long.</summary>
        private const int RunsPerCarefulRun = 10;

        private enum Seals
        {
            None,
            Random,
            Best,
        }

        public static void Print(GameRules rules, int runs)
        {
            var catalogue = new Catalogue(rules);
            Console.WriteLine("Share of days on which the Duty is met, and in brackets the share met on the first pull. The desk is always played without a mistake and with two claims. " +
                runs + " runs for each row, " + (runs / RunsPerCarefulRun) + " for the careful bot.");
            Console.WriteLine();
            foreach (Seals seals in Enum.GetValues<Seals>())
            {
                Console.WriteLine("### Seals: " + seals + "\n");
                Header();
                Row("Careful", seals, seed => new CarefulBot(seed, rules), runs / RunsPerCarefulRun);
                Row("Casual", seals, seed => new CasualBot(seed), runs);
                for (Suit suit = Suit.Paper; suit <= Suit.Coin; suit++)
                {
                    Suit one = suit;
                    Row("One line, " + suit, seals, seed => new OneLineBot(seed, rules, one), runs);
                }

                Row("One line, the suit of most Evidence", seals, seed => new OneLineBot(seed, rules, null), runs);
                Row("The same in the middle row", seals, seed => new OneLineBot(seed, rules, null, row: 1), runs);
                Row("The same, but locks only what scores", seals, seed => new OneLineBot(seed, rules, null, row: 1, LineLocks.WhatScores), runs);
                Row("The same, but always files as Paper", seals, seed => new OneLineBot(seed, rules, Suit.Paper, row: 1, LineLocks.WhatScores), runs);
                Console.WriteLine();
            }

            Console.WriteLine("### What carries the line (Paper, random seals)\n");
            Header();
            foreach (LineWithout without in new[] { LineWithout.Nothing, LineWithout.Pins, LineWithout.OneSuit, LineWithout.Locks, LineWithout.Reflips })
            {
                Row("Without " + without, Seals.Random, seed => new OneLineBot(seed, rules, Suit.Paper, without: without), runs);
            }

            void Header()
            {
                Console.WriteLine("| At the Board | " + string.Join(" | ", Enumerable.Range(1, Days).Select(d => "Day " + d + ", " + rules.Board.DutyOnDay(d))) + " | Median first pull |");
                Console.WriteLine("|---|" + string.Concat(Enumerable.Repeat("---|", Days + 1)));
            }

            void Row(string name, Seals seals, Func<ulong, BoardBot> bot, int count)
            {
                List<(bool Met, int Pulls, long First)[]> played = Enumerable.Range(0, count).AsParallel().Select(seed => Play((ulong)seed, seals, bot)).ToList();
                List<long> first = played.SelectMany(p => p).Select(p => p.First).OrderBy(v => v).ToList();
                Console.WriteLine("| " + name + " | " + string.Join(" | ", Enumerable.Range(0, Days).Select(d =>
                    Share(played.Count(p => p[d].Met)) + "% (" + Share(played.Count(p => p[d].Met && p[d].Pulls == 1)) + "%)")) + " | " + first[first.Count / 2] + " |");

                string Share(int of) => (100.0 * of / count).ToString("0", CultureInfo.InvariantCulture);
            }

            (bool Met, int Pulls, long First)[] Play(ulong seed, Seals seals, Func<ulong, BoardBot> makeBot)
            {
                Simulation run = Simulation.StartRun(seed, rules);
                RandomStream luck = RandomStream.Create(seed, 80);
                var player = new CaseSolver(catalogue, Care.WithTally);
                BoardBot bot = makeBot(seed);
                var days = new (bool, int, long)[Days];
                for (int day = 0; day < Days; day++)
                {
                    IReadOnlyList<SealDefinition> offer = run.Observe().Board.Offer;
                    if (seals != Seals.None && offer.Count > 0)
                    {
                        run.Execute(new TakeSeal(seals == Seals.Random ? luck.Range(0, offer.Count) : BestOf(offer, run.Observe().Board.Rack, luck, makeBot)));
                    }

                    run.Execute(new OpenPlatform());
                    player.PlayTrain(run);
                    run.Execute(new SendTrain());
                    bot.Play(run);
                    BoardView board = run.Observe().Board;
                    days[day] = (board.DutyMet, board.Results.Count, board.Results[0].Sheet.Total.Value);
                    run.Execute(new LeaveBoard());
                    run.Execute(new EndDay());
                }

                return days;
            }

            // Tries each seal on the hardest of these days with the same luck, and goes by the first pull.
            int BestOf(IReadOnlyList<SealDefinition> offer, IReadOnlyList<SealDefinition> rack, RandomStream luck, Func<ulong, BoardBot> makeBot)
            {
                ulong first = (ulong)luck.Range(0, int.MaxValue);
                return Enumerable.Range(0, offer.Count).OrderByDescending(i => Enumerable.Range(0, Tries).Average(n =>
                {
                    ulong seed = first + (ulong)n;
                    string[] ids = rack.Append(offer[i]).Select(s => s.Id).ToArray();
                    Simulation practice = BoardPractice.Start(seed, Days, ids, EvidenceDraw.FlawlessTrain(4, RandomStream.Create(seed, 81)), rules, BoardReport.Pressure);
                    makeBot(seed).Play(practice);
                    return Math.Log(1 + practice.Observe().Board.Results[0].Sheet.Total.Value);
                })).First();
            }
        }
    }
}
