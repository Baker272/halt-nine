#nullable enable
using System.Collections.Generic;
using System.Linq;
using Halt.Core.Board;
using Halt.Core.Desk;
using Halt.Core.Desk.Cases;
using Halt.Core.Desk.Facts;

namespace Halt.Bots.Solver
{
    /// <summary>A claim that names some fault, whether or not anybody has it.</summary>
    internal sealed class ClaimGuess
    {
        private ClaimGuess(Suit suit, FactRef first, FactRef? second)
        {
            Suit = suit;
            First = first;
            Second = second;
        }

        /// <summary>What kind of trouble it is about, so that the tally can rule it out.</summary>
        public Suit Suit { get; }

        public FactRef First { get; }

        public FactRef? Second { get; }

        /// <summary>The same for claims that are alike in different people.</summary>
        public (FactSource, FactField, FactSource?, FactField?) Shape => (First.Source, First.Field, Second?.Source, Second?.Field);

        /// <summary>
        /// Every claim that means something and that the game lets a player make right now about the
        /// person at the desk. Of the lines in the rulebook that say the same about different places it
        /// takes the first, because the game does not care which one a claim holds.
        /// </summary>
        public static List<ClaimGuess> AllFor(DeskView desk)
        {
            PassengerView passenger = desk.Passenger!;
            List<Fact> known = passenger.Documents.SelectMany(d => d.Facts).Concat(passenger.Statement).Concat(passenger.Face).ToList();
            List<Fact> lines = desk.Rulebook.Where(r => r.Ref.Field != FactField.RequiredDocument).GroupBy(r => r.Ref.Field).Select(g => g.First()).ToList();
            var guesses = new List<ClaimGuess>();
            foreach (Fact alone in known.Concat(desk.Rulebook.Where(r => r.Ref.Field == FactField.RequiredDocument)))
            {
                Add(alone, null);
            }

            for (int i = 0; i < known.Count; i++)
            {
                foreach (Fact other in known.Skip(i + 1).Concat(lines))
                {
                    Add(known[i], other);
                }
            }

            return guesses;

            void Add(Fact first, Fact? second)
            {
                ClaimMeaning meaning = ClaimReader.MeaningOf(first.Ref, second?.Ref);
                if (meaning != ClaimMeaning.Nothing)
                {
                    guesses.Add(new ClaimGuess(SuitOf(meaning), first.Ref, second?.Ref));
                }
            }
        }

        private static Suit SuitOf(ClaimMeaning meaning) => meaning switch
        {
            ClaimMeaning.WrongWeight => Suit.Goods,
            ClaimMeaning.WrongLean => Suit.Goods,
            ClaimMeaning.SomethingHidden => Suit.Goods,
            ClaimMeaning.ForbiddenGoods => Suit.Goods,
            ClaimMeaning.OwnerDisagrees => Suit.Word,
            ClaimMeaning.WrongStory => Suit.Word,
            ClaimMeaning.WrongLandmark => Suit.Word,
            _ => Suit.Paper,
        };
    }
}
