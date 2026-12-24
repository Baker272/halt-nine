#nullable enable
using System;
using System.Collections.Generic;
using Halt.Core.Desk.Bags;
using Halt.Core.Desk.Facts;
using Halt.Core.Voxels;

namespace Halt.Core.Desk.Cases
{
    /// <summary>Turns a case into facts with references. This is the only place that hands out references.</summary>
    internal static class CaseFacts
    {
        public static readonly FactRef ScaleWeight = new FactRef(FactSource.Scale, 0, FactField.Weight);

        /// <summary>Papers, face and first words. Looking and listening are free.</summary>
        public static List<Fact> Free(PersonRecord person)
        {
            var facts = new List<Fact>();
            for (int i = 0; i < person.Documents.Count; i++)
            {
                Add(facts, FactSource.Document, i, person.Documents[i].Details);
            }

            Add(facts, FactSource.Face, 0, person.Face);
            Add(facts, FactSource.Answer, 0, person.Statement);
            return facts;
        }

        /// <summary>The free facts and all that was brought up since.</summary>
        public static List<Fact> Known(PersonRecord person, Knowledge knowledge)
        {
            List<Fact> facts = Free(person);
            facts.AddRange(knowledge.Facts);
            return facts;
        }

        /// <summary>What the scale shows for the lean in one direction.</summary>
        public static FactRef Shown(FactField lean) => new FactRef(FactSource.Scale, 0, lean);

        /// <summary>What the scale should show for the lean, going by what lies open in the bag.</summary>
        public static FactRef Expected(FactField lean) => new FactRef(FactSource.Scale, 1, lean);

        public static List<Fact> OnTheScale(BagContents bag)
        {
            var facts = new List<Fact> { new Fact(ScaleWeight, FactValue.Of(FactKind.Weight, bag.Grams)) };
            AddLean(facts, bag.Lean, Shown);
            return facts;
        }

        /// <summary>Known once the bag was both weighed and opened. Every bag has these, so they give nothing away.</summary>
        public static List<Fact> ExpectedOnTheScale(BagContents bag)
        {
            var facts = new List<Fact>();
            AddLean(facts, bag.ExpectedLean, Expected);
            return facts;
        }

        public static Fact Goods(PackedItem item) => new Fact(
            new FactRef(FactSource.Bag, item.FactIndex, FactField.Goods), FactValue.Of(FactKind.Goods, item.GoodsId));

        /// <summary>How dark each hiding place is on the plate, empty ones included.</summary>
        public static List<Fact> Shadows(BagContents bag, XRayPlate plate)
        {
            var shadows = new List<Fact>();
            for (int i = 0; i < bag.Interior.HidingRooms.Count; i++)
            {
                VoxelBox room = bag.Interior.HidingRooms[i];
                int sum = 0;
                for (int y = room.LowY; y < room.HighY; y++)
                {
                    for (int x = room.LowX; x < room.HighX; x++)
                    {
                        sum += plate.Density(x, y, room.LowZ, room.HighZ);
                    }
                }

                var reference = new FactRef(FactSource.Plate, i, FactField.Shadow);
                shadows.Add(new Fact(reference, FactValue.Of(FactKind.Number, sum), bag.Interior.HidingSpaces[i].Name));
            }

            return shadows;
        }

        public static Fact Answer(int question, Reply reply) => new Fact(
            new FactRef(FactSource.Answer, question + 1, FactField.Reply), FactValue.Of(FactKind.Reply, (int)reply));

        /// <summary>Two facts can be asked about together when they are about the same kind of thing.</summary>
        public static bool AreComparable(Fact a, Fact b) =>
            !a.Ref.Equals(b.Ref) &&
            (a.Ref.Source != FactSource.Rulebook || b.Ref.Source != FactSource.Rulebook) &&
            (a.Value.Kind == b.Value.Kind || IsDateAndWeekday(a, b) || IsDateAndWeekday(b, a));

        private static bool IsDateAndWeekday(Fact a, Fact b) => a.Value.Kind == FactKind.Date && b.Value.Kind == FactKind.Weekday;

        private static void AddLean(List<Fact> facts, Lean lean, Func<FactField, FactRef> place)
        {
            facts.Add(new Fact(place(FactField.SideLean), FactValue.Of(FactKind.SideLean, checked((int)lean.X))));
            facts.Add(new Fact(place(FactField.DepthLean), FactValue.Of(FactKind.DepthLean, checked((int)lean.Z))));
        }

        private static void Add(List<Fact> facts, FactSource source, int index, IReadOnlyList<Detail> details)
        {
            foreach (Detail detail in details)
            {
                facts.Add(new Fact(new FactRef(source, index, detail.Field), detail.Value));
            }
        }
    }
}
