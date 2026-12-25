#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Halt.Core;
using Halt.Core.Board;
using Halt.Core.Rules;

namespace Halt.Bots.Board
{
    /// <summary>
    /// Plays like someone who knows the patterns and counts the pool. It lists sensible choices,
    /// tries each on random flips of the flaps that could come up, and takes the best average.
    /// It looks one flip ahead, so a perfect player would do a little better.
    /// </summary>
    public sealed class CarefulBot : BoardBot
    {
        private const int QuickTries = 8;
        private const int LongTries = 48;
        private const int Finalists = 8;

        /// <summary>The re-flips it counts on when it compares pins. More would only take longer.</summary>
        private const int ReflipsAhead = 2;

        private static readonly int[][] Rows = Enumerable.Range(0, 3).Select(r => Enumerable.Range(r * 5, 5).ToArray()).ToArray();

        private static readonly int[][] Shapes = Rows
            .Concat(Enumerable.Range(0, 5).Select(c => new[] { c, c + 5, c + 10 }))
            .Concat(Enumerable.Range(0, 3).Select(c => new[] { c, c + 6, c + 12 }))
            .Concat(Enumerable.Range(2, 3).Select(c => new[] { c, c + 4, c + 8 }))
            .Concat(Enumerable.Range(1, 3).Select(c => new[] { c, c + 4, c + 5, c + 6, c + 10 }))
            .ToArray();

        /// <summary>Where up to five pins of one suit can go, the first three in a pattern. Places mirrored from left to right are left out.</summary>
        private static readonly int[][] PinPlaces =
        {
            new[] { 7, 6, 8, 5, 9 }, new[] { 6, 5, 7, 8, 9 }, new[] { 2, 1, 3, 0, 4 }, new[] { 7, 2, 12, 6, 8 }, new[] { 12, 11, 13, 10, 14 }, new[] { 5, 0, 10, 6, 7 },
            new[] { 7, 1, 13, 6, 8 }, new[] { 6, 0, 12, 7, 8 }, new[] { 8, 2, 14, 7, 6 },
        };

        private readonly BoardRules _rules;

        public CarefulBot(ulong seed, GameRules rules)
            : base(seed)
        {
            _rules = rules.Board;
        }

        protected override IReadOnlyList<Pin> ChoosePins(Observation now)
        {
            int count = PinsThisPull(now);
            if (count == 0)
            {
                return Array.Empty<Pin>();
            }

            IReadOnlyList<Flap> evidence = now.Flaps.Evidence;
            var choices = new List<Pin[]>();
            for (Suit suit = Suit.Paper; suit <= Suit.Coin; suit++)
            {
                int[] best = Enumerable.Range(0, evidence.Count).OrderByDescending(i => Filed(evidence[i], suit).Value).Take(count).ToArray();
                choices.AddRange(PinPlaces.Select(place => best.Select((index, i) => new Pin(index, place[i], suit)).ToArray()));
            }

            choices.Add(DifferentSuits(evidence, count));

            var world = new World(now, _rules);
            CellFlap[][] boards = choices.Select(pins =>
            {
                var board = new CellFlap[BoardGrid.Cells];
                foreach (Pin pin in pins)
                {
                    board[pin.Cell] = new CellFlap(Filed(evidence[pin.EvidenceIndex], pin.Suit), true);
                }

                return board;
            }).ToArray();
            return choices[Best(choices.Count, i => TryWholePull(world, boards[i], now.Board))];
        }

        protected override HashSet<int>? ChooseKept(Observation now)
        {
            long missing = Missing(now.Board);
            long sure = now.Board.Preview!.Total.Value;
            if (sure >= missing)
            {
                return null;
            }

            var world = new World(now, _rules);
            CellFlap[] shown = now.Board.Cells.Select(c => new CellFlap(c.Flap, c.IsPinned)).ToArray();
            List<HashSet<int>> choices = KeepChoices(now, shown);
            (CellFlap[] Kept, List<Flap> Deck)[] starts = choices.Select(keep => world.Keep(shown, keep)).ToArray();
            int best = Best(choices.Count, i => Math.Min(missing, world.Value(world.Deal(starts[i].Kept, starts[i].Deck, Luck))), out double average);
            return average > sure ? choices[best] : null;
        }

        private Flap Filed(Flap evidence, Suit suit) =>
            new Flap(suit, evidence.Value + (evidence.Suit == suit ? _rules.TrueSuitBonus : 0));

        /// <summary>One suit each along the middle row, for a Clean Sheet.</summary>
        private static Pin[] DifferentSuits(IReadOnlyList<Flap> evidence, int count)
        {
            var free = new List<Suit> { Suit.Paper, Suit.Goods, Suit.Body, Suit.Word, Suit.Coin };
            return Enumerable.Range(0, evidence.Count).OrderByDescending(i => evidence[i].Value).Take(count).Select((index, i) =>
            {
                Suit suit = free.Contains(evidence[index].Suit) ? evidence[index].Suit : free[0];
                free.Remove(suit);
                return new Pin(index, 5 + i, suit);
            }).ToArray();
        }

        /// <summary>Plays a pull to its end, keeping only what already scores.</summary>
        private long TryWholePull(World world, CellFlap[] pinned, BoardView board)
        {
            long missing = Missing(board);
            CellFlap[] shown = world.Deal(pinned, world.Pool, Luck);
            ScoreSheet sheet = world.Score(shown);
            int reflips = Math.Min(ReflipsAhead, board.FreeReflipsLeft + (board.ReflipPrice == 0 ? 0 : board.Pressure / board.ReflipPrice));
            for (int i = 0; i < reflips && sheet.Total.Value < missing; i++)
            {
                (CellFlap[] kept, List<Flap> deck) = world.Keep(shown, ScoringCells(sheet));
                shown = world.Deal(kept, deck, Luck);
                sheet = world.Score(shown);
            }

            return Math.Min(missing, sheet.Total.Value);
        }

        private static List<HashSet<int>> KeepChoices(Observation now, CellFlap[] shown)
        {
            HashSet<int> scoring = ScoringCells(now.Board.Preview!);
            var single = new List<HashSet<int>> { new HashSet<int>(), scoring };
            for (Suit suit = Suit.Paper; suit <= Suit.Coin; suit++)
            {
                foreach (int[] shape in Shapes)
                {
                    single.Add(shape.Where(cell => shown[cell].Flap?.Suit == suit).ToHashSet());
                }
            }

            foreach (int[] row in Rows)
            {
                single.Add(row.Where(cell => shown[cell].Flap is { } flap && flap.Suit != Suit.Soot)
                    .GroupBy(cell => shown[cell].Flap!.Value.Suit)
                    .Select(suit => suit.OrderByDescending(cell => shown[cell].IsPinned).ThenByDescending(cell => shown[cell].Flap!.Value.Value).First())
                    .ToHashSet());
            }

            // Each on its own and on top of what already scores. The same cells twice are left out.
            var seen = new HashSet<int>();
            var choices = new List<HashSet<int>>();
            foreach (HashSet<int> keep in single.Concat(single.Select(s => s.Union(scoring).ToHashSet())))
            {
                keep.RemoveWhere(cell => shown[cell].IsPinned);
                bool somethingFlips = Enumerable.Range(0, BoardGrid.Cells).Any(cell => !shown[cell].IsPinned && !keep.Contains(cell));
                if (somethingFlips && seen.Add(keep.Sum(cell => 1 << cell)))
                {
                    choices.Add(keep);
                }
            }

            return choices;
        }

        private static int Best(int count, Func<int, long> tryOnce) => Best(count, tryOnce, out _);

        /// <summary>Tries every choice a few times, then the most promising ones for longer.</summary>
        private static int Best(int count, Func<int, long> tryOnce, out double average)
        {
            double Average(int choice, int tries) => Enumerable.Range(0, tries).Average(_ => (double)tryOnce(choice));

            (int choice, double value) = Enumerable.Range(0, count)
                .Select(i => (Choice: i, Value: Average(i, QuickTries)))
                .OrderByDescending(c => c.Value)
                .Take(Finalists)
                .Select(c => (c.Choice, Value: Average(c.Choice, LongTries)))
                .OrderByDescending(c => c.Value)
                .First();
            average = value;
            return choice;
        }

        /// <summary>What can still come up, as far as the player knows.</summary>
        private sealed class World
        {
            private readonly IReadOnlyList<SealDefinition> _rack;
            private readonly ScoreContext _context;

            public World(Observation now, BoardRules rules)
            {
                Pool = now.Flaps.Pool.ToList();
                _rack = now.Board.Rack;
                _context = new ScoreContext(rules, now.Board.Results.Count + 1);
            }

            public List<Flap> Pool { get; }

            public ScoreSheet Score(CellFlap[] board) => Scoring.Score(board, _rack, _context);

            public long Value(CellFlap[] board) => Score(board).Total.Value;

            /// <summary>The board with only the kept and pinned cells, and every flap that could fall into the others.</summary>
            public (CellFlap[] Board, List<Flap> Deck) Keep(CellFlap[] shown, HashSet<int> keep)
            {
                var board = new CellFlap[BoardGrid.Cells];
                var deck = new List<Flap>(Pool);
                for (int cell = 0; cell < board.Length; cell++)
                {
                    if (shown[cell].IsPinned)
                    {
                        board[cell] = shown[cell];
                    }
                    else if (keep.Contains(cell) && shown[cell].Flap is { } flap)
                    {
                        board[cell] = shown[cell];
                        deck.Remove(flap);
                    }
                }

                return (board, deck);
            }

            /// <summary>Fills the empty cells at random. Changes neither the board nor the deck it is given.</summary>
            public CellFlap[] Deal(CellFlap[] board, List<Flap> deck, Halt.Core.Randomness.RandomStream luck)
            {
                var dealt = (CellFlap[])board.Clone();
                Flap[] left = deck.ToArray();
                int next = 0;
                for (int cell = 0; cell < dealt.Length && next < left.Length; cell++)
                {
                    if (dealt[cell].Flap == null)
                    {
                        int pick = luck.Range(next, left.Length);
                        (left[next], left[pick]) = (left[pick], left[next]);
                        dealt[cell] = new CellFlap(left[next], false);
                        next++;
                    }
                }

                return dealt;
            }
        }
    }
}
