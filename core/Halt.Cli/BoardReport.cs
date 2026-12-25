#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Halt.Bots.Board;
using Halt.Core;
using Halt.Core.Board;
using Halt.Core.Randomness;
using Halt.Core.Rules;

namespace Halt.Cli
{
    /// <summary>Prints how often the bots meet the first three Duties and where each seal makes them pin, as a Markdown table.</summary>
    internal static class BoardReport
    {
        private const int Days = 3;
        private const int Passengers = 4;

        /// <summary>What a sensible day at the desk leaves for re-flips, from the choice report.</summary>
        public const int Pressure = 30;

        private static readonly (string Name, Func<RandomStream, List<Flap>> Draw)[] Hands =
        {
            ("0", luck => new List<Flap>()),
            ("4", luck => EvidenceDraw.FromGuilty(2, luck)),
            ("8", luck => EvidenceDraw.FromGuilty(4, luck)),
            ("Flawless train", luck => EvidenceDraw.FlawlessTrain(Passengers, luck)),
        };

        public static void Print(GameRules rules, int runs)
        {
            Console.WriteLine("Share of days on which the Duty is met. " + runs + " days for each number, so each is good to about " +
                (100 / Math.Sqrt(runs)).ToString("0", CultureInfo.InvariantCulture) + " points either way.");
            Console.WriteLine();
            Console.WriteLine("| Player | Seal | " + string.Join(" | ", Enumerable.Range(1, Days).SelectMany(day =>
                Hands.Select(h => "Day " + day + ", " + h.Name))) + " | Pins top, middle, bottom | Filed as Paper, Goods, Body, Word, Coin |");
            Console.WriteLine("|---|---|" + string.Concat(Enumerable.Repeat("---|", (Days * Hands.Length) + 2)));
            Row("Casual", "None", null);
            Row("Careful", "None", null);
            foreach (SealDefinition seal in rules.Seals)
            {
                Row("Careful", seal.Name, seal.Id);
            }

            void Row(string player, string name, string? sealId)
            {
                var shares = new List<string>();
                var pins = new List<(int Row, Suit Suit)>();
                for (int day = 1; day <= Days; day++)
                {
                    foreach ((_, Func<RandomStream, List<Flap>> draw) in Hands)
                    {
                        int today = day;
                        List<BoardView> played = Enumerable.Range(0, runs).AsParallel().Select(i => Play((ulong)i, today, player == "Casual", sealId, draw)).ToList();
                        shares.Add(Percent(played.Count(b => b.DutyMet), runs) + "%");
                        pins.AddRange(played.SelectMany(b => b.Results).SelectMany(r => Enumerable.Range(0, BoardGrid.Cells)
                            .Where(cell => r.Cells[cell].IsPinned).Select(cell => (BoardGrid.RowOf(cell), r.Cells[cell].Flap!.Value.Suit))));
                    }
                }

                shares.Add(string.Join(", ", Enumerable.Range(0, BoardGrid.Rows).Select(row => Percent(pins.Count(p => p.Row == row), pins.Count))));
                shares.Add(string.Join(", ", Enumerable.Range((int)Suit.Paper, 5).Select(suit => Percent(pins.Count(p => (int)p.Suit == suit), pins.Count))));
                Console.WriteLine("| " + player + " | " + name + " | " + string.Join(" | ", shares) + " |");
            }

            BoardView Play(ulong seed, int day, bool casual, string? sealId, Func<RandomStream, List<Flap>> draw)
            {
                string[] rack = sealId == null ? Array.Empty<string>() : new[] { sealId };
                Simulation run = BoardPractice.Start(seed, day, rack, draw(RandomStream.Create(seed, 78)), rules, Pressure);
                BoardBot bot = casual ? new CasualBot(seed) : (BoardBot)new CarefulBot(seed, rules);
                bot.Play(run);
                return run.Observe().Board;
            }

            static string Percent(int part, int all) => (100.0 * part / all).ToString("0", CultureInfo.InvariantCulture);
        }
    }
}
