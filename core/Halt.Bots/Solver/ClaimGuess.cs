#nullable enable
using System.Collections.Generic;
using System.Linq;
using Halt.Core.Board;
using Halt.Core.Desk;
using Halt.Core.Desk.Facts;

namespace Halt.Bots.Solver
{
    /// <summary>
    /// A claim that could be true about somebody's papers or story, as far as anyone can tell without
    /// comparing the two facts. There are none about the bag, because nothing about it is known
    /// before a tool was used.
    /// </summary>
    internal sealed class ClaimGuess
    {
        private ClaimGuess(Suit suit, FactRef wrong, FactRef? against)
        {
            Suit = suit;
            Wrong = wrong;
            Against = against;
        }

        public Suit Suit { get; }

        public FactRef Wrong { get; }

        public FactRef? Against { get; }

        /// <summary>The same for claims that are alike in different people.</summary>
        public (Suit Suit, FactField Wrong, FactSource? AgainstSource, FactField? Against) Shape => (Suit, Wrong.Field, Against?.Source, Against?.Field);

        /// <summary>Everything that makes sense to claim about the person at the desk.</summary>
        public static List<ClaimGuess> AllFor(DeskView desk)
        {
            PassengerView passenger = desk.Passenger!;
            var guesses = new List<ClaimGuess>();
            List<Fact> written = passenger.Documents.SelectMany(d => d.Facts).ToList();
            foreach (Fact required in desk.Rulebook.Where(r => r.Ref.Field == FactField.RequiredDocument))
            {
                Add(Suit.Paper, required);
            }

            foreach (DocumentView paper in passenger.Documents)
            {
                string region = paper.Facts.FirstOrDefault(f => f.Ref.Field == FactField.Region)?.Value.Text ?? "";
                foreach (Fact fact in paper.Facts)
                {
                    FactField? rule = RuleFor(fact.Ref.Field);
                    foreach (Fact line in desk.Rulebook.Where(r => r.Ref.Field == rule && (r.Subject.Length == 0 || r.Subject == region)))
                    {
                        Add(Suit.Paper, fact, line);
                    }

                    // Two papers, or a paper and the face.
                    foreach (Fact other in written.TakeWhile(w => w.Ref.Index < paper.Index).Concat(passenger.Face).Where(o => o.Ref.Field == fact.Ref.Field))
                    {
                        Add(Suit.Paper, fact, other);
                    }
                }
            }

            foreach (Fact place in written.Concat(passenger.Statement).Where(f => f.Value.Kind == FactKind.Place))
            {
                Add(Suit.Paper, place);
            }

            foreach (Fact said in passenger.Statement)
            {
                string going = passenger.Statement.FirstOrDefault(s => s.Ref.Field == FactField.Destination)?.Value.Text ?? "";
                IEnumerable<Fact> landmarks = desk.Rulebook.Where(r => r.Ref.Field == FactField.Landmark && r.Subject == going);
                foreach (Fact other in written.Concat(landmarks).Where(w => w.Ref.Field == said.Ref.Field))
                {
                    Add(Suit.Word, said, other);
                }
            }

            return guesses;

            void Add(Suit suit, Fact wrong, Fact? against = null) => guesses.Add(new ClaimGuess(suit, wrong.Ref, against?.Ref));
        }

        private static FactField? RuleFor(FactField field) => field switch
        {
            FactField.Expires => FactField.Today,
            FactField.Issued => FactField.ClosedOn,
            FactField.SealShape => FactField.SealShape,
            FactField.Serial => FactField.SerialMultiple,
            _ => null,
        };
    }
}
