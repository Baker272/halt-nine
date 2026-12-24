#nullable enable
using System.Collections.Generic;
using Halt.Core.Desk.Facts;
using Halt.Core.Randomness;
using Halt.Core.State;

namespace Halt.Core.Desk.Cases
{
    /// <summary>What somebody on the first day of a first run is there to teach.</summary>
    internal enum Lesson
    {
        /// <summary>None. This is any other day.</summary>
        None,

        /// <summary>Where everything is: an honest person with the two papers that everyone needs.</summary>
        Honest,

        /// <summary>Holding a paper against the rulebook: two plain faults, one of them seen at a glance.</summary>
        PlainFault,

        /// <summary>The tools: a bag much heavier than its waybill, with the goods in a hiding place.</summary>
        HeavyBag,

        /// <summary>Someone from the usual mix, but without papers that nobody asks for that day.</summary>
        Usual,
    }

    /// <summary>
    /// The cast of the first day of a player's very first run (decision 89). The honest one comes
    /// first, and the seed decides the order of the others and everything else about all of them.
    /// </summary>
    internal static class FirstDay
    {
        /// <summary>The waybill, the medical slip and what the rulebook says about them wait for later days.</summary>
        public static readonly DocumentKind[] RequiredPapers = { DocumentKind.Passport, DocumentKind.TransitCard };

        public static bool IsToday(RunState state) => state.Options.IsFirstRun && state.Flow.Day == 1;

        /// <summary>The lesson of each seat. More seats than lessons go to the usual mix.</summary>
        public static IReadOnlyList<Lesson> Cast(Rolls rolls, int seats)
        {
            var others = new List<Lesson> { Lesson.PlainFault, Lesson.HeavyBag };
            while (others.Count < seats - 1)
            {
                others.Add(Lesson.Usual);
            }

            rolls.For(RollPurpose.FirstDayCast, 1, 0).Shuffle(others);
            others.Insert(0, Lesson.Honest);
            return others;
        }

        /// <param name="usual">Who the seat would go to on any other day.</param>
        public static PassengerType TypeFor(Lesson lesson, PassengerType usual) => lesson switch
        {
            Lesson.Honest => PassengerType.Clean,
            Lesson.PlainFault => PassengerType.PaperFault,
            Lesson.HeavyBag => PassengerType.Smuggler,
            _ => usual,
        };

        /// <summary>Takes away the papers that a lesson does without.</summary>
        public static void KeepFewPapers(CaseDraft draft, Lesson lesson)
        {
            if (lesson == Lesson.Honest || lesson == Lesson.PlainFault)
            {
                draft.RemovePaper(DocumentKind.FreightWaybill);
            }

            if (lesson == Lesson.Honest || lesson == Lesson.HeavyBag)
            {
                draft.RemovePaper(draft.ReasonPaper);
            }
        }
    }
}
