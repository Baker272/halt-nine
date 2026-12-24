#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Halt.Core.Board;
using Halt.Core.Desk.Facts;
using Halt.Core.Randomness;

namespace Halt.Core.Desk.Cases
{
    /// <summary>Compares a stamp with what was really wrong and pays for it. See Master 5.4 and decision 25.</summary>
    internal static class Judge
    {
        private const int FlapsForGuilty = 2;
        private const int SootForMistake = 1;
        private const int SootForSealingAHuman = 2;

        /// <param name="verdict">Null when the train left first.</param>
        /// <param name="tells">What the detectors found in the case.</param>
        /// <param name="rulebook">Of the day the case belongs to.</param>
        public static CaseResult Close(
            PersonRecord person, Verdict? verdict, IReadOnlyList<Tell> tells, IReadOnlyList<Fact> rulebook, IReadOnlyList<Citation> citations,
            DeskRules rules, int day, RandomStream random)
        {
            Verdict right = RightVerdict(tells, rulebook);
            bool isRight = verdict == null ? tells.Count == 0 : verdict == right || (verdict == Verdict.Settle && right == Verdict.Pass);

            var marked = new List<Tell>();
            var foundSuits = new List<Suit>();
            foreach (Tell tell in tells)
            {
                bool found = IsCited(tell, citations);
                marked.Add(tell.AsFound(found));
                if (found && foundSuits.Count < FlapsForGuilty)
                {
                    foundSuits.Add(tell.Suit);
                }
            }

            int bonus = rules.ValueBonusOnDay(day);
            var flaps = new List<Flap>();
            if (verdict == Verdict.Seal)
            {
                AddSoot(SootForSealingAHuman);
            }
            else if (isRight && verdict == null)
            {
                // Nobody looked at them, so there is nothing to pay for.
            }
            else if (isRight && tells.Count == 0)
            {
                flaps.Add(new Flap(Suit.Coin, rules.CoinValue.Roll(random) + bonus));
            }
            else if (isRight)
            {
                for (int i = 0; i < FlapsForGuilty; i++)
                {
                    Suit suit = foundSuits.Count == 0 ? SuitOf(person.Type) : foundSuits[i < foundSuits.Count ? i : 0];
                    flaps.Add(Evidence(suit));
                }
            }
            else if (foundSuits.Count > 0)
            {
                flaps.Add(Evidence(foundSuits[0]));
            }
            else
            {
                AddSoot(SootForMistake);
            }

            return new CaseResult(person.Id, person.Name, person.Type, verdict, right, isRight, flaps, marked, person.Documents.Select(d => d.Kind).ToArray());

            Flap Evidence(Suit suit) => new Flap(suit, rules.EvidenceValue.Roll(random) + bonus);

            void AddSoot(int count)
            {
                for (int i = 0; i < count; i++)
                {
                    flaps.Add(Flap.Soot);
                }
            }
        }

        /// <summary>The strictest stamp any tell calls for, by the order in the rulebook. Pass when nothing is wrong.</summary>
        public static Verdict RightVerdict(IReadOnlyList<Tell> tells, IReadOnlyList<Fact> rulebook)
        {
            var right = Verdict.Pass;
            int strictest = -1;
            foreach (Tell tell in tells)
            {
                int strictness = StrictnessOf(tell.Demands, rulebook);
                if (strictness > strictest)
                {
                    right = tell.Demands;
                    strictest = strictness;
                }
            }

            return right;
        }

        private static int StrictnessOf(Verdict verdict, IReadOnlyList<Fact> rulebook)
        {
            for (int i = 0; i < rulebook.Count; i++)
            {
                if (rulebook[i].Ref.Field == FactField.StampOrder && rulebook[i].Value.Number == (int)verdict)
                {
                    return i;
                }
            }

            throw new InvalidOperationException("The rulebook does not say how strict " + verdict + " is.");
        }

        private static bool IsCited(Tell tell, IReadOnlyList<Citation> citations)
        {
            foreach (Citation citation in citations)
            {
                if (tell.IsProvenBy(citation.First, citation.Second))
                {
                    return true;
                }
            }

            return false;
        }

        private static Suit SuitOf(PassengerType type) => type switch
        {
            PassengerType.PaperFault => Suit.Paper,
            PassengerType.Smuggler => Suit.Goods,
            PassengerType.Liar => Suit.Word,
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, "This type gives no Evidence."),
        };
    }
}
