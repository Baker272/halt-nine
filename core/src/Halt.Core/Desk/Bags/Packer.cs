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
        /// Stacks the goods in the open rooms of the bag, one layer deep, so each of them can be seen
        /// from the front. Goods that no longer fit are left out and the next ones get their chance.
        /// </summary>
        public static List<PackedItem> PackRooms(IReadOnlyList<VoxelBox> rooms, IReadOnlyList<GoodsDefinition> goods, int most, RandomStream random)
        {
            var packed = new List<PackedItem>();
            var heights = new int[rooms.Count][];
            for (int i = 0; i < heights.Length; i++)
            {
                heights[i] = new int[rooms[i].HighX - rooms[i].LowX];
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
        /// Lays one thing in a hiding place where it pulls the bag to no side by more than this many
        /// grams. Null when there is no such place.
        /// </summary>
        public static PackedItem? PackLevel(BagInterior interior, VoxelBox room, GoodsDefinition item, int mostLean, GameRules rules, RandomStream random)
        {
            Lean before = BagContents.LeanOf(interior, interior.Moment);
            foreach (int turn in ShuffledTurns(random))
            {
                (int sizeX, int sizeY, int sizeZ) = Turns.SizeOf(item.Model.Volume, turn);
                var places = new List<PackedItem>();
                for (int x = room.LowX; x + sizeX <= room.HighX; x++)
                {
                    for (int z = room.LowZ; z + sizeZ <= room.HighZ && room.LowY + sizeY <= room.HighY; z++)
                    {
                        PackedItem place = At(item, turn, x, room.LowY, z);
                        Lean after = BagContents.LeanOf(interior, BagContents.MomentOf(interior, new[] { place }, rules));
                        if (Math.Abs(after.X - before.X) <= mostLean && Math.Abs(after.Z - before.Z) <= mostLean)
                        {
                            places.Add(place);
                        }
                    }
                }

                if (places.Count > 0)
                {
                    PackedItem chosen = random.Pick(places);
                    return At(item, turn, chosen.X, random.Range(room.LowY, room.HighY - sizeY + 1), chosen.Z);
                }
            }

            return null;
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
