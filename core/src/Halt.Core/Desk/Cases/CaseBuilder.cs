#nullable enable
using System.Collections.Generic;
using Halt.Core.Desk.Bags;
using Halt.Core.Desk.Facts;
using Halt.Core.Randomness;
using Halt.Core.Rules;
using Halt.Core.Voxels;
using Halt.Core.World;

namespace Halt.Core.Desk.Cases
{
    /// <summary>
    /// Makes one person: first the truth, then papers, bag and answers that follow from it. A look,
    /// a name and an origin are rolled without knowing the type, so none of them hints at it.
    /// </summary>
    internal static class CaseBuilder
    {
        private const int ShortestStay = 2;
        private const int LongestStay = 30;
        private const int OldestPassport = 1500;
        private const int NewestPassport = 20;
        private const int LongestValidity = 720;
        private const int SerialDigits = 6;

        /// <summary>Waybills are written in round numbers.</summary>
        private const int WaybillStep = 50;

        public static PersonRecord Build(int id, PassengerType type, int date, RandomStream random, GameRules rules)
        {
            WorldDefinition world = rules.World;
            PeopleDefinition people = world.People;
            string name = random.Pick(people.GivenNames) + " " + random.Pick(people.FamilyNames).Name;
            FactValue hat = FactValue.Of(FactKind.Hat, random.Pick(people.Hats).Id);
            FactValue scar = FactValue.Of(FactKind.Scar, random.Pick(people.Scars).Id);
            FactValue height = FactValue.Of(FactKind.Height, random.Range(people.LowestHeight, people.HighestHeight + 1));
            Region region = random.Pick(world.Regions);
            List<Place> stops = StopsOf(world);
            Place destination = random.Pick(stops);
            Place boardedAt = random.Pick(stops);
            while (boardedAt == destination && stops.Count > 1)
            {
                boardedAt = random.Pick(stops);
            }

            var bag = new BagRecord(random.Pick(rules.Bags).Id, new PackedItem[0]);
            BagInterior interior = BagInterior.Of(rules.ModelById(bag.ModelId), rules.Materials.ByKey(rules.Desk.PanelMaterial).Id);
            bag = new BagRecord(bag.ModelId, Packer.PackRooms(interior.Rooms, PickBelongings(rules, random), random));
            int declared = RoundToStep(new BagContents(bag, rules).Grams);

            var face = new[] { new Detail(FactField.Hat, hat), new Detail(FactField.Scar, scar), new Detail(FactField.Height, height) };
            FactValue nameValue = FactValue.Of(FactKind.Name, name);
            (int issued, int expires) = PassportDates(date, region, random);
            var passport = new Document(DocumentKind.Passport, new[]
            {
                new Detail(FactField.Name, nameValue),
                new Detail(FactField.Region, FactValue.Of(FactKind.Region, region.Term.Id)),
                new Detail(FactField.SealShape, FactValue.Of(FactKind.SealShape, region.SealShape.Id)),
                new Detail(FactField.Issued, FactValue.Of(FactKind.Date, issued)),
                new Detail(FactField.Expires, FactValue.Of(FactKind.Date, expires)),
                new Detail(FactField.Serial, FactValue.Of(FactKind.Number, Serial(region.SerialMultiple, random))),
                new Detail(FactField.Hat, hat),
                new Detail(FactField.Scar, scar),
                new Detail(FactField.Height, height),
            });
            var waybill = new Document(DocumentKind.FreightWaybill, new[]
            {
                new Detail(FactField.Name, nameValue),
                new Detail(FactField.Weight, FactValue.Of(FactKind.Weight, declared)),
            });
            var statement = new[]
            {
                new Detail(FactField.Destination, FactValue.Of(FactKind.Place, destination.Term.Id)),
                new Detail(FactField.Landmark, FactValue.Of(FactKind.Landmark, destination.Landmark.Id)),
                new Detail(FactField.StayDays, FactValue.Of(FactKind.Days, random.Range(ShortestStay, LongestStay + 1))),
                new Detail(FactField.Purpose, FactValue.Of(FactKind.Purpose, random.Pick(world.Purposes).Term.Id)),
                new Detail(FactField.BoardedAt, FactValue.Of(FactKind.Place, boardedAt.Term.Id)),
            };
            return new PersonRecord(id, type, face, new[] { passport, waybill }, statement, bag);
        }

        /// <summary>The sum of a serial number's digits, which the rulebook has a rule for.</summary>
        public static int DigitSum(int number)
        {
            int sum = 0;
            for (int rest = number; rest > 0; rest /= 10)
            {
                sum += rest % 10;
            }

            return sum;
        }

        private static List<Place> StopsOf(WorldDefinition world)
        {
            var stops = new List<Place>();
            foreach (Place place in world.Places)
            {
                if (place.IsOnLine)
                {
                    stops.Add(place);
                }
            }

            return stops;
        }

        private static List<GoodsDefinition> PickBelongings(GameRules rules, RandomStream random)
        {
            var allowed = new List<GoodsDefinition>();
            foreach (GoodsDefinition goods in rules.World.Goods)
            {
                if (goods.Contraband == ContrabandClass.None)
                {
                    allowed.Add(goods);
                }
            }

            random.Shuffle(allowed);
            int count = rules.Desk.Belongings.Roll(random);
            return allowed.GetRange(0, count < allowed.Count ? count : allowed.Count);
        }

        private static (int Issued, int Expires) PassportDates(int today, Region region, RandomStream random)
        {
            int issued;
            do
            {
                issued = today - random.Range(NewestPassport, OldestPassport + 1);
            }
            while (Calendar.WeekdayOf(issued) == region.ClosedWeekday);

            return (issued, today + random.Range(1, LongestValidity + 1));
        }

        private static int Serial(int multiple, RandomStream random)
        {
            int lowest = 1;
            for (int i = 1; i < SerialDigits; i++)
            {
                lowest *= 10;
            }

            int serial;
            do
            {
                serial = random.Range(lowest, lowest * 10);
            }
            while (DigitSum(serial) % multiple != 0);

            return serial;
        }

        private static int RoundToStep(int grams) => (grams + (WaybillStep / 2)) / WaybillStep * WaybillStep;
    }
}
