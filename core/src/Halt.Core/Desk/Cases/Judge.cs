#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Halt.Core.Board;
using Halt.Core.Desk.Facts;
using Halt.Core.Randomness;

namespace Halt.Core.Desk.Cases
{
    /// <summary>Compares a stamp with what was really wrong and pays for it. See Master 5.4 and decisions 25, 104 and 105.</summary>
    internal static class Judge
    {
        private const int FlapsForGuilty = 2;
        private const int FlapsForMistake = 1;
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

            // Each claim counts for one tell at most, also when it proves two.
            List<Tell> marked = tells.Select(tell => tell.AsFound(IsClaimed(tell, citations))).ToList();
            List<Tell> proven = OneForEach(citations, marked, out int wrongClaims);

            // A claim that proves nothing takes a proven tell away, the best paid ones last. Guessing must not pay.
            List<Tell> counted = proven.OrderBy(tell => tell.WasHidden ? 0 : 1).Take(Math.Max(0, proven.Count - wrongClaims)).ToList();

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
            else if (isRight && counted.Count == 0)
            {
                // Right by luck or by elimination. Evidence is what somebody showed, so this pays little.
                flaps.Add(new Flap(SuitOf(person.Type), rules.EvidenceValue.Low + bonus));
            }
            else if (counted.Count > 0)
            {
                PayFor(isRight ? FlapsForGuilty : FlapsForMistake);
            }
            else
            {
                AddSoot(SootForMistake);
            }

            return new CaseResult(
                person.Id, person.Name, person.Type, verdict, right, isRight, proven.Count > 0 && counted.Count == 0, flaps, marked,
                person.Documents.Select(d => d.Kind).ToArray());

            // A flap for each claim, hidden things first in line. What is left over goes to the first claim's suit.
            void PayFor(int count)
            {
                List<Tell> paid = counted.Take(count).OrderBy(marked.IndexOf).ToList();
                foreach (Tell tell in paid)
                {
                    int value = tell.WasHidden ? rules.EvidenceValue.High : rules.EvidenceValue.Roll(random);
                    flaps.Add(new Flap(tell.Suit, value + bonus));
                }

                while (flaps.Count < count)
                {
                    flaps.Add(new Flap(paid[0].Suit, rules.EvidenceValue.Roll(random) + bonus));
                }
            }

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

        private static bool IsClaimed(Tell tell, IReadOnlyList<Citation> citations) =>
            citations.Any(citation => tell.IsProvenBy(citation.First, citation.Second));

        /// <summary>A different tell for each right claim where there is one, hidden ones first.</summary>
        private static List<Tell> OneForEach(IReadOnlyList<Citation> citations, IReadOnlyList<Tell> tells, out int wrongClaims)
        {
            // Whoever proves the least chooses first, so that no claim takes the only tell of another one.
            List<List<Tell>> shown = citations
                .Select(citation => tells.Where(tell => tell.IsProvenBy(citation.First, citation.Second)).OrderBy(tell => tell.WasHidden ? 0 : 1).ToList())
                .OrderBy(proven => proven.Count)
                .ToList();
            var chosen = new List<Tell>();
            foreach (List<Tell> proven in shown)
            {
                Tell? next = proven.Find(tell => !chosen.Contains(tell));
                if (next != null)
                {
                    chosen.Add(next);
                }
            }

            wrongClaims = shown.Count(proven => proven.Count == 0);
            return chosen;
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
