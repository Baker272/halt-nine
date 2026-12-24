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
    /// clothes, and some leave other things at home so that the waybill still fits.
    /// </summary>
    internal static class Smuggling
    {
        private const int WaysToCarry = 4;

        public static void Plant(CaseDraft draft, RandomStream random, GameRules rules)
        {
            BagInterior interior = rules.EmptyBag(draft.BagModelId);
            List<GoodsDefinition> forbidden = ShuffleForbidden(random, rules);
            int way = random.Range(0, WaysToCarry);
            draft.Planted.Add(TellKind.ForbiddenGoods);
            draft.Planted.Add(TellKind.WeightMismatch);
            if (way == 0 && PackInPlainSight(draft, interior, forbidden, random, rules))
            {
                return;
            }

            draft.Items.Add(Hide(interior, forbidden, random));
            draft.Planted.Add(TellKind.SomethingHidden);
            if (Shows(draft, interior, rules))
            {
                draft.Planted.Add(TellKind.LeanMismatch);
                if (way == 1)
                {
                    // The weight fits now, so the lean has to be there to give it away.
                    draft.Paper(DocumentKind.FreightWaybill)[FactField.Weight] = CaseBuilder.Declared(CaseBuilder.Weigh(draft, rules));
                    draft.Planted.Remove(TellKind.WeightMismatch);
                }
            }
        }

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
                List<PackedItem> packed = Packer.PackRooms(interior.Rooms, all, all.Count, random);
                if (packed.Count == all.Count)
                {
                    draft.Items = packed;
                    return true;
                }
            }

            return false;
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

        /// <summary>True when the last thing packed makes the bag lean by more than the rulebook allows.</summary>
        private static bool Shows(CaseDraft draft, BagInterior interior, GameRules rules)
        {
            Lean with = BagContents.LeanOf(interior, BagContents.MomentOf(interior, draft.Items, rules));
            Lean without = BagContents.LeanOf(interior, BagContents.MomentOf(interior, draft.Items.GetRange(0, draft.Items.Count - 1), rules));
            int allowance = rules.Desk.Allowances.Lean;
            return Math.Abs(with.X - without.X) > allowance || Math.Abs(with.Z - without.Z) > allowance;
        }
    }
}
