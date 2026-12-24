#nullable enable
using System.Collections.Generic;
using System.Linq;
using Halt.Core;
using Halt.Core.Board;
using Halt.Core.Commands;
using Halt.Core.Desk;
using Halt.Core.Desk.Cases;
using Halt.Core.Events;

namespace Halt.Bots.Solver
{
    /// <summary>How many of the people whose case is still open have something wrong in their papers, their bag and their story.</summary>
    public readonly struct TrainTally
    {
        public static readonly IReadOnlyList<Suit> Suits = new[] { Suit.Paper, Suit.Goods, Suit.Word };

        private TrainTally(int papers, int goods, int words)
        {
            Papers = papers;
            Goods = goods;
            Words = words;
        }

        public static Halt.Core.Rules.GameRules? StandInRules;

        public int Papers { get; }

        public int Goods { get; }

        public int Words { get; }

        public static TrainTally Of(Simulation run)
        {
            // STAND-IN until DeskView.Tally exists.
            Simulation copy = Simulation.FromSnapshot(run.TakeSnapshot(), StandInRules!);
            IReadOnlyList<CaseResult> open = copy.Execute(new SendTrain()).Events.OfType<TrainLeft>().Single().Unprocessed;
            return new TrainTally(Count(Suit.Paper), Count(Suit.Goods), Count(Suit.Word));

            int Count(Suit suit) => open.Count(c => c.Tells.Any(t => t.Suit == suit));
        }

        public int Left(Suit suit) => suit == Suit.Paper ? Papers : suit == Suit.Goods ? Goods : Words;
    }
}
