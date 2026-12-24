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
    /// also take out clothes until the bag weighs and leans as before.
    /// </summary>
    internal static class Smuggling
    {
        private const int WaysToCarry = 6;

        private const int WaysToBeCareful = 2;
        private const int InPlainSight = 3;
        private const int WithFittingWaybill = 4;

        public static void Plant(CaseDraft draft, int today, IReadOnlyList<DocumentKind> required, RandomStream random, GameRules rules)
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
                PlantFreeTell(draft, today, required, random, rules);
            }
        }

        /// <summary>For someone who shall teach the tools: well hidden, and too heavy for the waybill.</summary>
        public static void PlantHeavy(CaseDraft draft, RandomStream random, GameRules rules)
        {
            draft.Planted.Add(TellKind.ForbiddenGoods);
            PackHidden(draft, rules.EmptyBag(draft.BagModelId), ShuffleForbidden(random, rules), fitsWaybill: false, random, rules);
        }

        /// <summary>
        /// Something wrong with the papers or the story. It calls for the same stamp as the goods, so
        /// that nobody who finds only this gets punished for it.
        /// </summary>
        private static void PlantFreeTell(CaseDraft draft, int today, IReadOnlyList<DocumentKind> required, RandomStream random, GameRules rules)
        {
            if (draft.Items.Exists(item => rules.World.GoodsById(item.GoodsId).Contraband == ContrabandClass.A))
            {
                Lies.Plant(draft, 1, random, rules);
                return;
            }

            // Without the waybill nobody could see what the scale has to say about the clumsy ones.
            PaperFaults.Plant(draft, 1, today, required, random, rules, keepsWaybill: draft.Planted.Contains(TellKind.WeightMismatch));
        }

        private static void PackHidden(
            CaseDraft draft, BagInterior interior, List<GoodsDefinition> forbidden, bool fitsWaybill, RandomStream random, GameRules rules)
        {
            draft.Items.Add(Hide(interior, forbidden, random));
            draft.Planted.Add(TellKind.SomethingHidden);
            bool leans = !Packer.IsWithin(BagContents.LeanGapOf(interior, Clothes.MomentOf(draft.Clothes, rules), draft.Items, rules), rules.Desk.Allowances.Lean);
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
                List<PackedItem>? packed = Packer.PackWithinAllowance(interior, draft.Clothes, all, all.Count, rules, random);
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
        /// Takes as much cloth out of the folds near the hiding place as the goods weigh, and lays them
        /// so that the bag leans as it did. So the weight, the waybill, the lean and all that lies open
        /// stay those of the honest person this was a moment ago. False when no place does that.
        /// </summary>
        private static bool PackLevel(CaseDraft draft, BagInterior interior, List<GoodsDefinition> forbidden, RandomStream random, GameRules rules)
        {
            MassMoment others = BagContents.MomentOf(interior, default, draft.Items, rules);
            Lean wanted = BagContents.LeanOf(interior, others.Plus(Clothes.MomentOf(draft.Clothes, rules)));
            Lean expected = BagContents.ExpectedLeanOf(interior, draft.Items, rules);
            var rooms = new List<VoxelBox>(interior.HidingRooms);
            var pieces = new List<int>();
            for (int i = 0; i < draft.Clothes.Count; i++)
            {
                pieces.Add(i);
            }

            foreach (GoodsDefinition contraband in forbidden)
            {
                long mass = rules.Turned(new PackedItem(contraband.Term.Id, 0, 0, 0, 0)).Moment.Mass;
                random.Shuffle(rooms);
                random.Shuffle(pieces);
                foreach (VoxelBox room in rooms)
                {
                    // The first piece that works would do, but taking the best keeps careful bags from leaning a little to one side.
                    long closest = long.MaxValue;
                    PackedItem? best = null;
                    List<FoldedCloth> left = draft.Clothes;
                    foreach (int piece in pieces)
                    {
                        List<FoldedCloth>? lighter = Clothes.Lighten(draft.Clothes, piece, mass);
                        if (lighter == null)
                        {
                            break;
                        }

                        MassMoment without = others.Plus(Clothes.MomentOf(lighter, rules));
                        PackedItem? hidden = Packer.PackForLean(interior, room, contraband, without, expected, wanted, rules, random, out long distance);
                        if (hidden != null && distance < closest)
                        {
                            closest = distance;
                            best = hidden;
                            left = lighter;
                        }
                    }

                    if (best != null)
                    {
                        draft.Clothes = left;
                        draft.Items.Add(best);
                        draft.Planted.Add(TellKind.SomethingHidden);
                        KeepWaybillWithinAllowance(draft, rules);
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>Folds come in whole voxels, so the weight can change by a gram. That must not break a waybill that was only just right.</summary>
        private static void KeepWaybillWithinAllowance(CaseDraft draft, GameRules rules)
        {
            int grams = checked((int)CaseBuilder.Weigh(draft, rules));
            int allowance = rules.Desk.Allowances.Weight;
            DetailSheet waybill = draft.Paper(DocumentKind.FreightWaybill);
            waybill[FactField.Weight] = FactValue.Of(
                FactKind.Weight, Math.Clamp(waybill[FactField.Weight].Number, grams - allowance, grams + allowance));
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
