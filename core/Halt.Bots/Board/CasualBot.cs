#nullable enable
using System.Collections.Generic;
using System.Linq;
using Halt.Core;
using Halt.Core.Board;

namespace Halt.Bots.Board
{
    /// <summary>
    /// Plays like someone on their first day: pins Evidence side by side in the middle row under
    /// the suit most of it has, keeps what already scores and flips the rest.
    /// </summary>
    public sealed class CasualBot : BoardBot
    {
        private const int FirstCell = 6;

        /// <summary>As many pins as fit beside each other from <see cref="FirstCell"/> on.</summary>
        private const int PinsFromThere = 4;

        public CasualBot(ulong seed)
            : base(seed)
        {
        }

        protected override IReadOnlyList<Pin> ChoosePins(Observation now)
        {
            int count = PinsThisPull(now);
            if (count == 0)
            {
                return System.Array.Empty<Pin>();
            }

            IReadOnlyList<Flap> evidence = now.Flaps.Evidence;
            Suit suit = evidence.GroupBy(f => f.Suit).OrderByDescending(g => g.Count()).ThenBy(g => g.Key).First().Key;
            return Enumerable.Range(0, evidence.Count)
                .OrderByDescending(i => evidence[i].Suit == suit).ThenByDescending(i => evidence[i].Value)
                .Take(count)
                .Select((index, place) => new Pin(index, FirstCell + place - (count > PinsFromThere ? 1 : 0), suit))
                .ToArray();
        }

        protected override HashSet<int>? ChooseKept(Observation now)
        {
            HashSet<int> scoring = ScoringCells(now.Board.Preview!);
            bool done = now.Board.Preview!.Total.Value >= Missing(now.Board) || scoring.Count == BoardGrid.Cells;
            return done ? null : scoring;
        }
    }
}
