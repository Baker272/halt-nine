#nullable enable
using System;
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
    /// Puts one forbidden thing into an honest bag. Most hide it. Some just pack it with their
    /// clothes, some leave other things at home so that the waybill still fits, and the careful ones
    /// also lay it where the bag stays level.
    /// </summary>
    internal static class Smuggling
    {
        private const int WaysToCarry = 6;

        /// <summary>Half of them, but only two bags in three have a hiding place for it. That makes one in three.</summary>
        private const int WaysToBeCareful = 3;
        private const int InPlainSight = 3;
        private const int WithFittingWaybill = 4;

        public static void Plant(CaseDraft draft, int today, bool needsSlip, RandomStream random, GameRules rules)
        {
            BagInterior interior = rules.EmptyBag(draft.BagModelId);
            List<GoodsDefinition> forbidden = ShuffleForbidden(random, rules);
            int way = random.Range(0, WaysToCarry);
            draft.Planted.Add(TellKind.ForbiddenGoods);
            bool isCareful = way < WaysToBeCareful && PackLevel(draft, interior, forbidden, random, rules);
            if (!isCareful && !(way == InPlainSight && PackInPlainSight(draft, interior, forbidden, random, rules)))
            {
                PackHidden(draft, interior, forbidden, fitsWaybill: way == WithFittingWaybill, random, rules);
            }

            // The scale says nothing about careful people, so something that costs nothing to see has to.
            if (isCareful || CaseBuilder.RollExtraTell(random))
            {
                PlantFreeTell(draft, today, needsSlip, random, rules);
            }
        }

        /// <summary>
        /// Something wrong with the papers or the story. It calls for the same stamp as the goods, so
        /// that nobody who finds only this gets punished for it.
        /// </summary>
        private static void PlantFreeTell(CaseDraft draft, int today, bool needsSlip, RandomStream random, GameRules rules)
        {
            if (draft.Items.Exists(item => rules.World.GoodsById(item.GoodsId).Contraband == ContrabandClass.A))
            {
                Lies.Plant(draft, 1, random, rules);
                return;
            }

            PaperFaults.Plant(draft, 1, today, needsSlip, random, rules);
            if (!draft.Has(DocumentKind.FreightWaybill))
            {
                draft.Planted.Remove(TellKind.WeightMismatch);
            }
        }

        private static bool PackLevel(CaseDraft draft, BagInterior interior, List<GoodsDefinition> forbidden, RandomStream random, GameRules rules)
        {
            PackedItem? hidden = HideLevel(draft, interior, forbidden, random, rules);
            if (hidden == null)
            {
                return false;
            }

            draft.Items.Add(hidden);
            draft.Planted.Add(TellKind.SomethingHidden);
            FitWaybill(draft, rules);
            return true;
        }

        private static void PackHidden(
            CaseDraft draft, BagInterior interior, List<GoodsDefinition> forbidden, bool fitsWaybill, RandomStream random, GameRules rules)
        {
            draft.Items.Add(Hide(interior, forbidden, random));
            draft.Planted.Add(TellKind.SomethingHidden);
            bool leans = !Packer.IsWithin(BagContents.LeanGapOf(interior, draft.Items, rules), rules.Desk.Allowances.Lean);
            if (leans)
            {
                draft.Planted.Add(TellKind.LeanMismatch);
            }

            if (leans && fitsWaybill)
            {
                FitWaybill(draft, rules);
            }
            else
            {
                draft.Planted.Add(TellKind.WeightMismatch);
            }
        }

        private static void FitWaybill(CaseDraft draft, GameRules rules) =>
            draft.Paper(DocumentKind.FreightWaybill)[FactField.Weight] = CaseBuilder.Declared(CaseBuilder.Weigh(draft, rules));

        /// <summary>First one class, then the other, so that both are equally common in every bag they fit in.</summary>
        private static List<GoodsDefinition> ShuffleForbidden(RandomStream random, GameRules rules)
        {
            ContrabandClass first = random.Range(0, 2) == 0 ? ContrabandClass.A : ContrabandClass.B;
            var goods = new List<GoodsDefinition>(rules.World.Goods);
            goods.RemoveAll(g => g.Contraband != ContrabandClass.A && g.Contraband != ContrabandClass.B);
            random.Shuffle(goods);
            List<GoodsDefinition> sorted = goods.FindAll(g => g.Contraband == first);
            sorted.AddRange(goods.FindAll(g => g.Contraband != first));
            return sorted;
        }

        /// <summary>Packs the bag again with the forbidden thing among the rest. False when nothing fits.</summary>
        private static bool PackInPlainSight(
            CaseDraft draft, BagInterior interior, List<GoodsDefinition> forbidden, RandomStream random, GameRules rules)
        {
            var belongings = new List<GoodsDefinition>();
            foreach (PackedItem item in draft.Items)
            {
                belongings.Add(rules.World.GoodsById(item.GoodsId));
            }

            foreach (GoodsDefinition contraband in forbidden)
            {
                var all = new List<GoodsDefinition>(belongings);
                all.Insert(random.Range(0, all.Count + 1), contraband);
                List<PackedItem>? packed = Packer.PackWithinAllowance(interior, all, all.Count, rules, random);
                if (packed != null && packed.Count == all.Count)
                {
                    draft.Items = packed;
                    draft.Planted.Add(TellKind.WeightMismatch);
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Picks the place by an honest bag of the same kind, so that the scale is off by as much as
        /// it would be for anyone. That takes a hiding place across the middle of the bag. In any other
        /// one only very light things would do, and those would all lean the same way.
        /// </summary>
        private static PackedItem? HideLevel(
            CaseDraft draft, BagInterior interior, List<GoodsDefinition> forbidden, RandomStream random, GameRules rules)
        {
            Lean wanted = BagContents.LeanGapOf(interior, CaseBuilder.PackBelongings(interior, random, rules), rules);
            int middleX = interior.Volume.SizeX / 2;
            int middleZ = interior.Volume.SizeZ / 2;
            foreach (GoodsDefinition contraband in forbidden)
            {
                foreach (VoxelBox room in interior.HidingRooms)
                {
                    if (middleX < room.LowX || middleX >= room.HighX || middleZ < room.LowZ || middleZ >= room.HighZ)
                    {
                        continue;
                    }

                    PackedItem? hidden = Packer.PackForGap(interior, room, contraband, draft.Items, wanted, rules, random);
                    if (hidden != null)
                    {
                        return hidden;
                    }
                }
            }

            return null;
        }

        private static PackedItem Hide(BagInterior interior, List<GoodsDefinition> forbidden, RandomStream random)
        {
            foreach (GoodsDefinition contraband in forbidden)
            {
                var rooms = new List<VoxelBox>(interior.HidingRooms);
                random.Shuffle(rooms);
                foreach (VoxelBox room in rooms)
                {
                    PackedItem? hidden = Packer.PackHidden(room, contraband, random);
                    if (hidden != null)
                    {
                        return hidden;
                    }
                }
            }

            throw new InvalidOperationException("Nothing forbidden fits into " + interior.Model.Id + ".");
        }
    }
}
