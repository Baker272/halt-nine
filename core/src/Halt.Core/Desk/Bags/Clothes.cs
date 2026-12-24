#nullable enable
using System;
using System.Collections.Generic;
using Halt.Core.Randomness;
using Halt.Core.Rules;
using Halt.Core.Voxels;

namespace Halt.Core.Desk.Bags
{
    /// <summary>
    /// The folded clothes on the floor of the open rooms. Everyone has them, and part of their weight
    /// is out of sight. So nobody can add up what lies open and see that something is missing.
    /// </summary>
    internal static class Clothes
    {
        /// <summary>In voxels.</summary>
        private const int UsualWidth = 20;
        private const int WidthVaries = 3;
        private const int DepthVaries = 2;

        /// <summary>One piece may be this much fuller or emptier than the bag as a whole, in percent of what fits.</summary>
        private const int FillVaries = 12;

        public static List<FoldedCloth> Roll(BagInterior interior, RandomStream random, GameRules rules)
        {
            var clothes = new List<FoldedCloth>();
            foreach (VoxelBox room in interior.Rooms)
            {
                AddRow(clothes, interior, room, random, rules);
            }

            long most = 0;
            foreach (FoldedCloth piece in clothes)
            {
                most += piece.MostUnseen(rules);
            }

            NumberRange grams = rules.Desk.Clothes.UnseenGrams;
            long lowest = Math.Min(most, MassOf(grams.Low, interior));
            long highest = Math.Min(most, MassOf(grams.High, interior));
            int percent = random.Range(checked((int)(((lowest * 100) + most - 1) / most)), checked((int)(highest * 100 / most)) + 1);
            long sum;
            do
            {
                sum = 0;
                for (int i = 0; i < clothes.Count; i++)
                {
                    // Per mille on top, so that the weight takes any value and not only some.
                    int fill = Math.Clamp((10 * (percent + random.Range(-FillVaries, FillVaries + 1))) + random.Range(0, 10), 0, 1000);
                    clothes[i] = clothes[i].With(checked((int)((long)clothes[i].MostUnseen(rules) * fill / 1000)));
                    sum += clothes[i].Unseen;
                }
            }
            while (sum < lowest);
            return clothes;
        }

        public static MassMoment MomentOf(IReadOnlyList<FoldedCloth> clothes, GameRules rules)
        {
            MassMoment sum = default;
            foreach (FoldedCloth piece in clothes)
            {
                sum = sum.Plus(piece.MomentIn(rules));
            }

            return sum;
        }

        /// <summary>
        /// The same clothes with this much taken out of their folds, first from one piece and then from
        /// its nearest neighbours. They look the same as before. Null when there is not enough in them.
        /// </summary>
        public static List<FoldedCloth>? Lighten(IReadOnlyList<FoldedCloth> clothes, int first, long mass)
        {
            var lighter = new List<FoldedCloth>(clothes);
            var order = new List<int>();
            for (int i = 0; i < clothes.Count; i++)
            {
                order.Add(i);
            }

            order.Sort((a, b) => DistanceTo(a) != DistanceTo(b) ? DistanceTo(a).CompareTo(DistanceTo(b)) : a.CompareTo(b));
            foreach (int i in order)
            {
                int taken = checked((int)Math.Min(mass, lighter[i].Unseen));
                lighter[i] = lighter[i].With(lighter[i].Unseen - taken);
                mass -= taken;
            }

            return mass == 0 ? lighter : null;

            int DistanceTo(int i) => Math.Abs(clothes[i].Box.LowX + clothes[i].Box.HighX - clothes[first].Box.LowX - clothes[first].Box.HighX);
        }

        /// <summary>One piece beside the other. They lie about as far from the front of the bag as from its back, so that they hardly make it lean.</summary>
        private static void AddRow(List<FoldedCloth> clothes, BagInterior interior, VoxelBox room, RandomStream random, GameRules rules)
        {
            int level = interior.Volume.SizeZ - room.LowZ;
            int width = room.HighX - room.LowX;
            int count = Math.Max(1, (width + (UsualWidth / 2)) / UsualWidth);
            int low = room.LowX;
            for (int i = 1; i <= count; i++)
            {
                int high = i == count ? room.HighX : room.LowX + (width * i / count) + random.Range(-WidthVaries, WidthVaries + 1);
                byte cover = rules.ClothCovers[random.Range(0, rules.ClothCovers.Count)];
                int height = Math.Min(rules.Desk.Clothes.Height.Roll(random), room.HighY - room.LowY);
                int highZ = Math.Min(room.HighZ, level + random.Range(-DepthVaries, DepthVaries + 1));
                clothes.Add(new FoldedCloth(cover, new VoxelBox(low, room.LowY, room.LowZ, high, room.LowY + height, highZ), 0));
                low = high;
            }
        }

        private static long MassOf(int grams, BagInterior interior) =>
            grams * MassMoment.DensityPerGram / MassMoment.CubicMillimetres(interior.Model.VoxelMillimetres);
    }
}
