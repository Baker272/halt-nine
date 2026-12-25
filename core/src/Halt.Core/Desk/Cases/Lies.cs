#nullable enable
using System.Collections.Generic;
using Halt.Core.Desk.Facts;
using Halt.Core.Randomness;
using Halt.Core.Rules;
using Halt.Core.World;

namespace Halt.Core.Desk.Cases
{
    /// <summary>Gives someone good papers and a story that does not fit them.</summary>
    internal static class Lies
    {
        private const int LongestStayError = 9;
        private const int LongestHeightError = 12;

        // Only one of these is not about words, so two lies can always be caught by listening. The town
        // comes before its landmark, because whoever names another town also names a sight in it.
        private static readonly TellKind[] InPlantingOrder =
        {
            TellKind.PhotoMismatch, TellKind.WrongStay, TellKind.WrongDestination, TellKind.WrongLandmark, TellKind.WrongOrigin,
            TellKind.WrongPurpose,
        };

        public static void Plant(CaseDraft draft, int count, RandomStream random, GameRules rules)
        {
            var chosen = new List<TellKind>(InPlantingOrder);
            random.Shuffle(chosen);
            chosen.RemoveRange(count, chosen.Count - count);
            foreach (TellKind lie in InPlantingOrder)
            {
                if (chosen.Contains(lie))
                {
                    draft.Planted.Add(lie);
                    PlantOne(lie, draft, random, rules);
                }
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
                case TellKind.WrongDestination:
                    Place real = stops.Find(s => s.Term.Id == draft.Statement[FactField.Destination].Text)!;
                    Place claimed = PaperFaults.PickOther(stops, real, draft.Theme.Destinations, stop => stop.Term.Id, random);
                    draft.Statement[FactField.Destination] = FactValue.Of(FactKind.Place, claimed.Term.Id);
                    draft.Statement[FactField.Landmark] = FactValue.Of(FactKind.Landmark, claimed.Landmark.Id);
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
                    draft.Statement[FactField.Purpose] = FactValue.Of(FactKind.Purpose, draft.Theme.Purposes.Pick(purposes, purpose => purpose.Term.Id, random).Term.Id);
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
