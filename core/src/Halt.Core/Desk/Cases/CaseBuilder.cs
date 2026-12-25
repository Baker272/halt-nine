#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Halt.Core.Desk.Bags;
using Halt.Core.Desk.Facts;
using Halt.Core.Randomness;
using Halt.Core.Rules;
using Halt.Core.Voxels;
using Halt.Core.World;

namespace Halt.Core.Desk.Cases
{
    /// <summary>
    /// Makes one person: first the truth, then papers, bag and words that follow from it, and last
    /// whatever is wrong. The honest part is rolled before anything looks at the type, so the same
    /// stream gives the same person with or without trouble. No look, name or origin hints at it.
    /// </summary>
    internal static class CaseBuilder
    {
        private const int ShortestStay = 2;
        private const int LongestStay = 30;
        private const int OldestPassport = 1500;
        private const int NewestPassport = 20;
        private const int LongestValidity = 720;
        private const int LongestSlipValidity = 60;

        /// <summary>Everyone guilty has to give themselves away twice. Smugglers do it with the goods.</summary>
        private const int FewestTells = 2;

        /// <summary>One in this many has a third thing wrong, so that two finds never prove that this was all.</summary>
        private const int OneInHasAThird = 4;

        private const int MostTriesToPack = 50;

        /// <summary>Waybills are written in round numbers.</summary>
        private const int WaybillStep = 50;

        /// <param name="theme">What today's train is like.</param>
        /// <param name="lesson">Fits the type, see <see cref="FirstDay.TypeFor"/>.</param>
        public static CaseDraft Build(
            PassengerType type, string name, DayTheme theme, IReadOnlyList<Fact> rulebook, RandomStream random, GameRules rules, Lesson lesson = Lesson.None)
        {
            var bulletin = new Inspection(Array.Empty<DocumentKind>(), Array.Empty<Fact>(), rulebook);
            int today = bulletin.Line(FactField.Today)!.Value.Number;
            IReadOnlyList<DocumentKind> required = RequiredPapers(rulebook);
            CaseDraft draft = BuildHonest(type, name, theme, today, required.Contains(DocumentKind.MedicalSlip), random, rules);
            FirstDay.KeepFewPapers(draft, lesson);
            if (lesson == Lesson.None || lesson == Lesson.Usual)
            {
                OddDetails.Add(draft, today, random, rules, mayHaveSlip: lesson == Lesson.None);
            }

            switch (type)
            {
                case PassengerType.PaperFault when lesson == Lesson.PlainFault:
                    PaperFaults.PlantPlain(draft, FewestTells, today, required, random, rules);
                    break;
                case PassengerType.Smuggler when lesson == Lesson.HeavyBag:
                    Smuggling.PlantHeavy(draft, random, rules);
                    break;
                case PassengerType.PaperFault:
                    PaperFaults.Plant(draft, RollTells(random), today, required, random, rules);
                    break;
                case PassengerType.Smuggler:
                    Smuggling.Plant(draft, today, required, random, rules);
                    break;
                case PassengerType.Liar:
                    Lies.Plant(draft, RollTells(random), random, rules);
                    break;
            }

            return draft;
        }

        /// <summary>True for one in four.</summary>
        public static bool RollExtraTell(RandomStream random) => random.Range(0, OneInHasAThird) == 0;

        /// <summary>The papers that everyone needs, in the order of the rulebook.</summary>
        private static IReadOnlyList<DocumentKind> RequiredPapers(IReadOnlyList<Fact> rulebook) =>
            rulebook.Where(line => line.Ref.Field == FactField.RequiredDocument).Select(line => (DocumentKind)line.Value.Number).ToArray();

        public static List<Place> PlacesOf(WorldDefinition world, bool onLine)
        {
            var places = new List<Place>();
            foreach (Place place in world.Places)
            {
                if (place.IsOnLine == onLine)
                {
                    places.Add(place);
                }
            }

            return places;
        }

        /// <summary>A slip that is good for a few more weeks.</summary>
        public static void AddSlip(CaseDraft draft, int today, RandomStream random)
        {
            DetailSheet slip = draft.AddPaper(DocumentKind.MedicalSlip);
            slip[FactField.Name] = draft.Passport[FactField.Name];
            slip[FactField.Expires] = FactValue.Of(FactKind.Date, today + random.Range(1, LongestSlipValidity + 1));
        }

        /// <summary>What a waybill says for this weight.</summary>
        public static FactValue Declared(long grams) =>
            FactValue.Of(FactKind.Weight, checked((int)((grams + (WaybillStep / 2)) / WaybillStep * WaybillStep)));

        /// <summary>What the bag weighs with everything that is in it.</summary>
        public static long Weigh(CaseDraft draft, GameRules rules)
        {
            BagInterior interior = rules.EmptyBag(draft.BagModelId);
            return BagContents.MomentOf(interior, Clothes.MomentOf(draft.Clothes, rules), draft.Items, rules).Grams(interior.Model.VoxelMillimetres);
        }

        /// <summary>What an honest person takes along: clothes first, then the things on top.</summary>
        private static void PackBelongings(CaseDraft draft, RandomStream random, GameRules rules)
        {
            // Rolled once, so that a second try never means fewer things.
            BagInterior interior = rules.EmptyBag(draft.BagModelId);
            int count = rules.Desk.Belongings.Roll(random);
            for (int i = 0; i < MostTriesToPack; i++)
            {
                List<FoldedCloth> clothes = Clothes.Roll(interior, random, rules);
                List<PackedItem>? packed = Packer.PackWithinAllowance(interior, clothes, ShuffleBelongings(draft.Theme, rules, random), count, rules, random);
                if (packed != null)
                {
                    draft.Clothes = clothes;
                    draft.Items = packed;
                    return;
                }
            }

            throw new InvalidOperationException("Nobody can pack " + draft.BagModelId + " without making it lean.");
        }

        private static int RollTells(RandomStream random) => RollExtraTell(random) ? FewestTells + 1 : FewestTells;

        private static CaseDraft BuildHonest(
            PassengerType type, string fullName, DayTheme theme, int today, bool needsSlip, RandomStream random, GameRules rules)
        {
            WorldDefinition world = rules.World;
            PeopleDefinition people = world.People;
            FactValue name = FactValue.Of(FactKind.Name, fullName);
            Region region = random.Pick(world.Regions);
            List<Place> stops = PlacesOf(world, onLine: true);
            Place to = theme.Destinations.Pick(stops, stop => stop.Term.Id, random);
            Place from = PaperFaults.PickOther(stops, to, random);
            FactValue destination = FactValue.Of(FactKind.Place, to.Term.Id);
            FactValue boardedAt = FactValue.Of(FactKind.Place, from.Term.Id);
            FactValue stay = FactValue.Of(FactKind.Days, random.Range(ShortestStay, LongestStay + 1));
            Purpose purpose = theme.Purposes.Pick(world.Purposes, reasonToTravel => reasonToTravel.Term.Id, random);
            FactValue reason = FactValue.Of(FactKind.Purpose, purpose.Term.Id);

            var draft = new CaseDraft(type, theme, random.Pick(people.Bodies), theme.Bags.Pick(rules.Bags, bag => bag.Id, random).Id)
            {
                ReasonPaper = purpose.IsWork ? DocumentKind.WorkOrder : DocumentKind.InvitationLetter,
            };
            PackBelongings(draft, random, rules);

            draft.Face[FactField.Hat] = FactValue.Of(FactKind.Hat, theme.Hats.Pick(people.Hats, hat => hat.Id, random).Id);
            draft.Face[FactField.Scar] = FactValue.Of(FactKind.Scar, random.Pick(people.Scars).Id);
            draft.Face[FactField.Height] = FactValue.Of(FactKind.Height, random.Range(people.LowestHeight, people.HighestHeight + 1));

            DetailSheet passport = draft.AddPaper(DocumentKind.Passport);
            passport[FactField.Name] = name;
            passport[FactField.Region] = FactValue.Of(FactKind.Region, region.Term.Id);
            passport[FactField.SealShape] = FactValue.Of(FactKind.SealShape, region.SealShape.Id);
            passport[FactField.Issued] = FactValue.Of(FactKind.Date, RollIssued(today, region, random));
            passport[FactField.Expires] = FactValue.Of(FactKind.Date, today + random.Range(1, LongestValidity + 1));
            passport[FactField.Serial] = FactValue.Of(FactKind.Number, SerialNumber.Roll(region.SerialMultiple, isReal: true, random));
            foreach (Detail mark in draft.Face.Details)
            {
                passport[mark.Field] = mark.Value;
            }

            DetailSheet card = draft.AddPaper(DocumentKind.TransitCard);
            card[FactField.Name] = name;
            card[FactField.BoardedAt] = boardedAt;
            card[FactField.Destination] = destination;
            card[FactField.StayDays] = stay;

            DetailSheet order = draft.AddPaper(draft.ReasonPaper);
            order[FactField.Name] = name;
            order[FactField.Purpose] = reason;
            order[FactField.Destination] = destination;
            order[FactField.StayDays] = stay;

            DetailSheet waybill = draft.AddPaper(DocumentKind.FreightWaybill);
            waybill[FactField.Name] = name;
            waybill[FactField.Weight] = Declared(Weigh(draft, rules));
            if (needsSlip)
            {
                AddSlip(draft, today, random);
            }

            draft.Statement[FactField.Destination] = destination;
            draft.Statement[FactField.Landmark] = FactValue.Of(FactKind.Landmark, to.Landmark.Id);
            draft.Statement[FactField.StayDays] = stay;
            draft.Statement[FactField.Purpose] = reason;
            draft.Statement[FactField.BoardedAt] = boardedAt;
            return draft;
        }

        private static List<GoodsDefinition> ShuffleBelongings(DayTheme theme, GameRules rules, RandomStream random)
        {
            var allowed = new List<GoodsDefinition>();
            foreach (GoodsDefinition goods in rules.World.Goods)
            {
                if (goods.Contraband == ContrabandClass.None)
                {
                    allowed.Add(goods);
                }
            }

            theme.Belongings.Shuffle(allowed, goods => goods.Term.Id, random);
            return allowed;
        }

        private static int RollIssued(int today, Region region, RandomStream random)
        {
            int issued;
            do
            {
                issued = today - random.Range(NewestPassport, OldestPassport + 1);
            }
            while (Calendar.WeekdayOf(issued) == region.ClosedWeekday);

            return issued;
        }
    }
}
