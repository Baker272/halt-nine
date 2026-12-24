#nullable enable
using System.Collections.Generic;
using Halt.Core.Desk.Facts;
using Halt.Core.Randomness;
using Halt.Core.Rules;
using Halt.Core.World;

namespace Halt.Core.Desk.Cases
{
    /// <summary>Gives someone good papers and a story that does not fit them, at least twice.</summary>
    internal static class Lies
    {
        private const int LiesPerCase = 2;
        private const int LongestStayError = 9;
        private const int LongestHeightError = 12;

        public static void Plant(CaseDraft draft, RandomStream random, GameRules rules)
        {
            // Only one of these is not about words, so every liar can be caught by listening.
            var kinds = new List<TellKind>
            {
                TellKind.PhotoMismatch, TellKind.WrongStay, TellKind.WrongLandmark, TellKind.WrongOrigin, TellKind.WrongPurpose,
            };
            random.Shuffle(kinds);
            for (int i = 0; i < LiesPerCase; i++)
            {
                draft.Planted.Add(kinds[i]);
                PlantOne(kinds[i], draft, random, rules);
            }
        }

        private static void PlantOne(TellKind lie, CaseDraft draft, RandomStream random, GameRules rules)
        {
            WorldDefinition world = rules.World;
            List<Place> stops = CaseBuilder.PlacesOf(world, onLine: true);
            switch (lie)
            {
                case TellKind.PhotoMismatch:
                    PlantStolenPassport(draft, random, rules);
                    break;
                case TellKind.WrongStay:
                    int days = draft.Statement[FactField.StayDays].Number + random.Range(2, LongestStayError + 1);
                    draft.Statement[FactField.StayDays] = FactValue.Of(FactKind.Days, days);
                    break;
                case TellKind.WrongLandmark:
                    Place town = stops.Find(s => s.Term.Id == draft.Statement[FactField.Destination].Text)!;
                    draft.Statement[FactField.Landmark] =
                        FactValue.Of(FactKind.Landmark, PaperFaults.PickOther(world.Places, town, random).Landmark.Id);
                    break;
                case TellKind.WrongOrigin:
                    Place boarded = stops.Find(s => s.Term.Id == draft.Statement[FactField.BoardedAt].Text)!;
                    draft.Statement[FactField.BoardedAt] =
                        FactValue.Of(FactKind.Place, PaperFaults.PickOther(stops, boarded, random).Term.Id);
                    break;
                case TellKind.WrongPurpose:
                    var purposes = new List<Purpose>(world.Purposes);
                    purposes.RemoveAll(p => p.Term.Id == draft.Statement[FactField.Purpose].Text);
                    draft.Statement[FactField.Purpose] = FactValue.Of(FactKind.Purpose, random.Pick(purposes).Term.Id);
                    break;
            }
        }

        /// <summary>The photo shows somebody else, with another scar or another height.</summary>
        private static void PlantStolenPassport(CaseDraft draft, RandomStream random, GameRules rules)
        {
            if (random.Range(0, 2) == 0)
            {
                var scars = new List<Term>(rules.World.People.Scars);
                scars.RemoveAll(s => s.Id == draft.Face[FactField.Scar].Text);
                draft.Passport[FactField.Scar] = FactValue.Of(FactKind.Scar, random.Pick(scars).Id);
                return;
            }

            // Toward the middle, so that nobody gets an impossible height.
            int height = draft.Face[FactField.Height].Number;
            int middle = (rules.World.People.LowestHeight + rules.World.People.HighestHeight) / 2;
            int difference = rules.Desk.Allowances.Height + random.Range(2, LongestHeightError + 1);
            draft.Passport[FactField.Height] = FactValue.Of(FactKind.Height, height > middle ? height - difference : height + difference);
        }
    }
}
