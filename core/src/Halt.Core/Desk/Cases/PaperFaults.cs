#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Halt.Core.Desk.Facts;
using Halt.Core.Randomness;
using Halt.Core.Rules;
using Halt.Core.World;

namespace Halt.Core.Desk.Cases
{
    /// <summary>Spoils the papers of someone in ways that have nothing to do with each other.</summary>
    internal static class PaperFaults
    {
        private const int LongestExpired = 400;
        private const int OldestSpoiled = 1200;
        private const int OldestPlain = 600;
        private const int LongestStayError = 9;

        // A missing paper comes last, so that it is never one that was just spoiled.
        private static readonly TellKind[] InPlantingOrder =
        {
            TellKind.Expired, TellKind.IssuedOnClosedDay, TellKind.WrongSealShape, TellKind.BadSerial, TellKind.NotOnThisLine,
            TellKind.PapersDisagree, TellKind.NameSpelledTwoWays, TellKind.MissingDocument,
        };

        // Every two of these have one in them that anyone sees who reads the date or counts the papers.
        private static readonly TellKind[] Plain = { TellKind.Expired, TellKind.WrongSealShape, TellKind.MissingDocument };

        /// <param name="required">The papers that everyone needs today.</param>
        public static void Plant(
            CaseDraft draft, int count, int today, IReadOnlyList<DocumentKind> required, RandomStream random, GameRules rules, bool keepsWaybill = false) =>
            PlantFrom(InPlantingOrder, draft, count, today, required, random, rules, keepsWaybill, isPlain: false);

        /// <summary>Only faults that are easy to see, and passports that ran out more than a year ago.</summary>
        public static void PlantPlain(
            CaseDraft draft, int count, int today, IReadOnlyList<DocumentKind> required, RandomStream random, GameRules rules) =>
            PlantFrom(Plain, draft, count, today, required, random, rules, keepsWaybill: false, isPlain: true);

        private static void PlantFrom(
            IReadOnlyList<TellKind> kinds, CaseDraft draft, int count, int today, IReadOnlyList<DocumentKind> required, RandomStream random,
            GameRules rules, bool keepsWaybill, bool isPlain)
        {
            bool needsSlip = required.Contains(DocumentKind.MedicalSlip);
            WorldDefinition world = rules.World;
            Region region = RegionOf(draft, world);
            var spoiled = new HashSet<DocumentKind> { DocumentKind.Passport };
            if (keepsWaybill)
            {
                spoiled.Add(DocumentKind.FreightWaybill);
            }

            var chosen = new List<TellKind>(kinds);
            random.Shuffle(chosen);
            chosen.RemoveRange(count, chosen.Count - count);
            if (!needsSlip && chosen.Contains(TellKind.PapersDisagree) && chosen.Contains(TellKind.NameSpelledTwoWays))
            {
                // Between them these two can use up every paper that could be missing.
                chosen.Remove(TellKind.MissingDocument);
            }

            foreach (TellKind fault in InPlantingOrder)
            {
                // With few required papers, all of them can be spoiled already. The fairness check then asks for another try.
                if (chosen.Contains(fault) && (fault != TellKind.MissingDocument || Unspoiled(required).Count > 0))
                {
                    draft.Planted.Add(fault);
                    PlantOne(fault);
                }
            }

            void PlantOne(TellKind fault)
            {
                switch (fault)
                {
                    case TellKind.Expired:
                        PlantExpired();
                        break;
                    case TellKind.IssuedOnClosedDay:
                        int issued = draft.Passport[FactField.Issued].Number;
                        int daysSince = (Calendar.WeekdayOf(issued) - region.ClosedWeekday + Calendar.DaysPerWeek) % Calendar.DaysPerWeek;
                        draft.Passport[FactField.Issued] = FactValue.Of(FactKind.Date, issued - daysSince);
                        break;
                    case TellKind.WrongSealShape:
                        draft.Passport[FactField.SealShape] = FactValue.Of(FactKind.SealShape, PickOther(world.Regions, region, random).SealShape.Id);
                        break;
                    case TellKind.BadSerial:
                        draft.Passport[FactField.Serial] = FactValue.Of(FactKind.Number, SerialNumber.Roll(region.SerialMultiple, isReal: false, random));
                        break;
                    case TellKind.NotOnThisLine:
                        Place place = random.Pick(CaseBuilder.PlacesOf(world, onLine: false));
                        FactValue town = FactValue.Of(FactKind.Place, place.Term.Id);
                        if (random.Range(0, 2) == 0)
                        {
                            draft.Paper(DocumentKind.TransitCard)[FactField.BoardedAt] = town;
                            draft.Statement[FactField.BoardedAt] = town;
                            break;
                        }

                        draft.Paper(DocumentKind.TransitCard)[FactField.Destination] = town;
                        draft.Paper(draft.ReasonPaper)[FactField.Destination] = town;
                        draft.Statement[FactField.Destination] = town;
                        draft.Statement[FactField.Landmark] = FactValue.Of(FactKind.Landmark, place.Landmark.Id);
                        break;
                    case TellKind.PapersDisagree:
                        PlantDisagreement();
                        break;
                    case TellKind.NameSpelledTwoWays:
                        DocumentKind misspelled = PickUnspoiled(
                            new[] { draft.ReasonPaper, DocumentKind.TransitCard, DocumentKind.FreightWaybill, DocumentKind.MedicalSlip });
                        draft.Paper(misspelled)[FactField.Name] = Misspell(draft.Passport[FactField.Name], world.People);
                        break;
                    case TellKind.MissingDocument:
                        draft.RemovePaper(PickUnspoiled(required));
                        break;
                }
            }

            void PlantExpired()
            {
                if (needsSlip && !isPlain && random.Range(0, 2) == 0)
                {
                    draft.Paper(DocumentKind.MedicalSlip)[FactField.Expires] = FactValue.Of(FactKind.Date, today - random.Range(1, Calendar.DaysPerMonth));
                    spoiled.Add(DocumentKind.MedicalSlip);
                    return;
                }

                int expired = today - region.GraceDays - (isPlain
                    ? random.Range(Calendar.DaysPerYear + 1, OldestPlain + 1)
                    : random.Range(1, LongestExpired + 1));
                int issued;
                do
                {
                    issued = expired - random.Range(Calendar.DaysPerYear, OldestSpoiled + 1);
                }
                while (Calendar.WeekdayOf(issued) == region.ClosedWeekday);

                draft.Passport[FactField.Issued] = FactValue.Of(FactKind.Date, issued);
                draft.Passport[FactField.Expires] = FactValue.Of(FactKind.Date, expired);
            }

            void PlantDisagreement()
            {
                DocumentKind wrong = random.Range(0, 2) == 0 ? DocumentKind.TransitCard : draft.ReasonPaper;
                spoiled.Add(DocumentKind.TransitCard);
                spoiled.Add(draft.ReasonPaper);
                DetailSheet sheet = draft.Paper(wrong);

                // Someone bound for a place off the line already has trouble with that.
                List<Place> stops = CaseBuilder.PlacesOf(world, onLine: true);
                Place? to = stops.Find(s => s.Term.Id == sheet[FactField.Destination].Text);
                if (to != null && random.Range(0, 2) == 0)
                {
                    sheet[FactField.Destination] = FactValue.Of(FactKind.Place, PickOther(stops, to, draft.Theme.Destinations, stop => stop.Term.Id, random).Term.Id);
                }
                else
                {
                    sheet[FactField.StayDays] = FactValue.Of(FactKind.Days, sheet[FactField.StayDays].Number + random.Range(2, LongestStayError + 1));
                }
            }

            DocumentKind PickUnspoiled(IReadOnlyList<DocumentKind> from)
            {
                DocumentKind picked = random.Pick(Unspoiled(from));
                spoiled.Add(picked);
                return picked;
            }

            List<DocumentKind> Unspoiled(IReadOnlyList<DocumentKind> from)
            {
                var left = new List<DocumentKind>();
                foreach (DocumentKind kind in from)
                {
                    if (draft.Has(kind) && !spoiled.Contains(kind))
                    {
                        left.Add(kind);
                    }
                }

                return left;
            }
        }

        /// <summary>Any entry but this one.</summary>
        public static T PickOther<T>(IReadOnlyList<T> list, T not, RandomStream random)
            where T : class
        {
            var others = new List<T>(list);
            others.Remove(not);
            return random.Pick(others);
        }

        /// <summary>Any entry but this one, as likely as the day makes it.</summary>
        public static T PickOther<T>(IReadOnlyList<T> list, T not, Odds odds, Func<T, string> idOf, RandomStream random)
            where T : class
        {
            var others = new List<T>(list);
            others.Remove(not);
            return odds.Pick(others, idOf, random);
        }

        private static Region RegionOf(CaseDraft draft, WorldDefinition world)
        {
            foreach (Region region in world.Regions)
            {
                if (region.Term.Id == draft.Passport[FactField.Region].Text)
                {
                    return region;
                }
            }

            throw new KeyNotFoundException("The passport is from a region that does not exist.");
        }

        private static FactValue Misspell(FactValue name, PeopleDefinition people)
        {
            foreach (FamilyName family in people.FamilyNames)
            {
                if (name.Text.EndsWith(" " + family.Name, StringComparison.Ordinal))
                {
                    return FactValue.Of(FactKind.Name, name.Text.Substring(0, name.Text.Length - family.Name.Length) + family.Slip);
                }
            }

            throw new KeyNotFoundException("Nobody is called " + name.Text + ".");
        }
    }
}
