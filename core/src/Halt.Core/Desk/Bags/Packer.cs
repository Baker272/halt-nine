#nullable enable
using System;
using System.Collections.Generic;
using Halt.Core.Randomness;
using Halt.Core.Rules;
using Halt.Core.Voxels;
using Halt.Core.World;

namespace Halt.Core.Desk.Bags
{
    /// <summary>Puts things into a bag so that nothing overlaps.</summary>
    internal static class Packer
    {
        /// <summary>
        /// Stacks the goods on the clothes in the open rooms of the bag, one layer deep, so each of them can be seen
        /// from the front. Goods that no longer fit are left out and the next ones get their chance.
        /// </summary>
        public static List<PackedItem> PackRooms(
            IReadOnlyList<VoxelBox> rooms, IReadOnlyList<FoldedCloth> clothes, IReadOnlyList<GoodsDefinition> goods, int most, RandomStream random)
        {
            var packed = new List<PackedItem>();
            var heights = new int[rooms.Count][];
            for (int i = 0; i < heights.Length; i++)
            {
                heights[i] = HeightsIn(rooms[i], clothes);
            }

            foreach (GoodsDefinition item in goods)
            {
                if (packed.Count == most)
                {
                    break;
                }

                PackedItem? placed = null;
                for (int i = 0; i < heights.Length && placed == null; i++)
                {
                    placed = Stack(rooms[i], heights[i], item, random);
                }

                if (placed != null)
                {
                    packed.Add(placed);
                }
            }

            return packed;
        }

        /// <summary>Lays one thing anywhere in a hiding place. Null when it is too big for it.</summary>
        public static PackedItem? PackHidden(VoxelBox room, GoodsDefinition item, RandomStream random)
        {
            foreach (int turn in ShuffledTurns(random))
            {
                (int sizeX, int sizeY, int sizeZ) = Turns.SizeOf(item.Model.Volume, turn);
                int spareX = room.HighX - room.LowX - sizeX;
                int spareY = room.HighY - room.LowY - sizeY;
                int spareZ = room.HighZ - room.LowZ - sizeZ;
                if (spareX >= 0 && spareY >= 0 && spareZ >= 0)
                {
                    int x = room.LowX + random.Range(0, spareX + 1);
                    int y = room.LowY + random.Range(0, spareY + 1);
                    return At(item, turn, x, y, room.LowZ + random.Range(0, spareZ + 1));
                }
            }

            return null;
        }

        /// <summary>
        /// Packs until the scale and the clerk agree as well as the rulebook asks, so that an honest bag
        /// never looks wrong. Null when no try works.
        /// </summary>
        public static List<PackedItem>? PackWithinAllowance(
            BagInterior interior, IReadOnlyList<FoldedCloth> clothes, IReadOnlyList<GoodsDefinition> goods, int most, GameRules rules, RandomStream random)
        {
            const int Tries = 20;
            MassMoment cloth = Clothes.MomentOf(clothes, rules);
            for (int i = 0; i < Tries; i++)
            {
                List<PackedItem> packed = PackRooms(interior.Rooms, clothes, goods, most, random);
                if (IsWithin(BagContents.LeanGapOf(interior, cloth, packed, rules), rules.Desk.Allowances.Lean))
                {
                    return packed;
                }
            }

            return null;
        }

        /// <summary>
        /// Lays one thing in a hiding place so that the bag leans as asked for. Null when no place
        /// comes close enough.
        /// </summary>
        /// <param name="others">The weight of the bag with all that lies in it already.</param>
        /// <param name="expected">What the clerk expects of the bag.</param>
        /// <param name="distance">How far the lean is from the wanted one, in grams.</param>
        public static PackedItem? PackForLean(
            BagInterior interior, VoxelBox room, GoodsDefinition item, MassMoment others, Lean expected, Lean wanted, GameRules rules, RandomStream random,
            out long distance)
        {
            // Moving a heavy thing by one voxel can change the lean by 50 g or more.
            const int CloseEnough = 25;
            long smallest = CloseEnough + 1;
            PackedItem? best = null;
            foreach (int turn in ShuffledTurns(random))
            {
                (int sizeX, int sizeY, int sizeZ) = Turns.SizeOf(item.Model.Volume, turn);
                if (room.LowY + sizeY > room.HighY)
                {
                    continue;
                }

                MassMoment moment = rules.Turned(At(item, turn, 0, 0, 0)).Moment;
                int y = random.Range(room.LowY, room.HighY - sizeY + 1);
                for (int x = room.LowX; x + sizeX <= room.HighX; x++)
                {
                    for (int z = room.LowZ; z + sizeZ <= room.HighZ; z++)
                    {
                        Lean real = BagContents.LeanOf(interior, others.Plus(moment.Moved(x, y, z)));
                        long off = Math.Max(Math.Abs(real.X - wanted.X), Math.Abs(real.Z - wanted.Z));
                        if (off < smallest && IsWithin(new Lean(real.X - expected.X, real.Z - expected.Z), rules.Desk.Allowances.Lean))
                        {
                            smallest = off;
                            best = At(item, turn, x, y, z);
                        }
                    }
                }
            }

            distance = smallest;
            return best;
        }

        /// <summary>True when neither side is off by more than this.</summary>
        public static bool IsWithin(Lean gap, int most) => Math.Abs(gap.X) <= most && Math.Abs(gap.Z) <= most;

        /// <summary>How high the clothes lie at each place across the room.</summary>
        private static int[] HeightsIn(VoxelBox room, IReadOnlyList<FoldedCloth> clothes)
        {
            var heights = new int[room.HighX - room.LowX];
            foreach (FoldedCloth piece in clothes)
            {
                if (room.Contains(piece.Box))
                {
                    Array.Fill(heights, piece.Box.HighY - room.LowY, piece.Box.LowX - room.LowX, piece.Box.HighX - piece.Box.LowX);
                }
            }

            return heights;
        }

        private static PackedItem? Stack(VoxelBox room, int[] heights, GoodsDefinition item, RandomStream random)
        {
            foreach (int turn in ShuffledTurns(random))
            {
                (int sizeX, int sizeY, int sizeZ) = Turns.SizeOf(item.Model.Volume, turn);
                int spareZ = room.HighZ - room.LowZ - sizeZ;
                if (spareZ >= 0 && FindSpot(heights, sizeX, sizeY, room.HighY - room.LowY, random) is (int x, int y))
                {
                    Array.Fill(heights, y + sizeY, x, sizeX);
                    return At(item, turn, room.LowX + x, room.LowY + y, room.LowZ + random.Range(0, spareZ + 1));
                }
            }

            return null;
        }

        private static PackedItem At(GoodsDefinition item, int turn, int x, int y, int z) =>
            new PackedItem(item.Term.Id, checked((byte)turn), checked((byte)x), checked((byte)y), checked((byte)z));

        /// <summary>The lowest place where it fits, pushed to one end so that the rest keeps the most room.</summary>
        private static (int X, int Y)? FindSpot(int[] heights, int sizeX, int sizeY, int roomY, RandomStream random)
        {
            int lowest = int.MaxValue;
            int first = 0;
            int last = 0;
            for (int start = 0; start + sizeX <= heights.Length; start++)
            {
                int rest = 0;
                for (int i = 0; i < sizeX; i++)
                {
                    rest = Math.Max(rest, heights[start + i]);
                }

                if (rest < lowest)
                {
                    lowest = rest;
                    first = start;
                }

                if (rest == lowest)
                {
                    last = start;
                }
            }

            if (lowest == int.MaxValue || lowest + sizeY > roomY)
            {
                return null;
            }

            return (random.Range(0, 2) == 0 ? first : last, lowest);
        }

        private static int[] ShuffledTurns(RandomStream random)
        {
            var turns = new int[Turns.Count];
            for (int i = 0; i < turns.Length; i++)
            {
                turns[i] = i;
            }

            random.Shuffle(turns);
            return turns;
        }
    }
}
