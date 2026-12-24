#nullable enable
using System;
using Halt.Core.Rules;
using Halt.Core.Serialization;
using Halt.Core.Voxels;

namespace Halt.Core.Desk.Bags
{
    /// <summary>
    /// One folded piece of clothing. The outside is one layer of cloth that opening the bag shows.
    /// Inside are more folds, light or heavy or hardly any, and nobody can tell without the plate or
    /// a cut. It is no thing: it has no fact and no name, and it is never forbidden.
    /// </summary>
    internal sealed class FoldedCloth
    {
        public const int SmallestStoredSize = (9 * sizeof(byte)) + sizeof(int);

        /// <summary>The cloth in front is this thick, so that a groove never opens the inside.</summary>
        public const int FrontWall = 2;

        /// <summary>No side may be shorter, or nothing fits inside.</summary>
        public const int Smallest = FrontWall + 2;

        private const int LowestFold = 2;

        /// <param name="cover">The id of the material that shows.</param>
        /// <param name="creases">Any number. It decides how high each fold is and on which side it stops short.</param>
        /// <param name="hasUnderside">Needed where the floor of the room has gaps that someone could look through.</param>
        /// <param name="unseen">The weight of the folds inside, as densities added up. See <see cref="MassMoment.Mass"/>.</param>
        public FoldedCloth(byte cover, byte creases, VoxelBox box, bool hasUnderside, int unseen)
        {
            Cover = cover;
            Creases = creases;
            Box = box;
            HasUnderside = hasUnderside;
            Unseen = unseen;
        }

        public byte Cover { get; }

        public byte Creases { get; }

        public VoxelBox Box { get; }

        /// <summary>False when the inside reaches down to the floor of the bag, where there is nothing to see.</summary>
        public bool HasUnderside { get; }

        public int Unseen { get; }

        private VoxelBox Inside => new VoxelBox(Box.LowX + 1, Box.LowY + (HasUnderside ? 1 : 0), Box.LowZ + FrontWall, Box.HighX - 1, Box.HighY - 1, Box.HighZ - 1);

        /// <summary>The most that can be folded inside.</summary>
        public int MostUnseen(GameRules rules) => VoxelsIn(Inside) * rules.Materials.DensityOf(rules.HeavyCloth);

        public FoldedCloth With(int unseen) => new FoldedCloth(Cover, Creases, Box, HasUnderside, unseen);

        public MassMoment MomentIn(GameRules rules)
        {
            var alone = new VoxelVolume(Box.HighX - Box.LowX, Box.HighY - Box.LowY, Box.HighZ - Box.LowZ);
            new FoldedCloth(Cover, Creases, alone.Bounds, HasUnderside, Unseen).PlaceInto(alone, rules);
            return Balance.Of(alone, rules.Materials).Moved(Box.LowX, Box.LowY, Box.LowZ);
        }

        /// <summary>
        /// Light folds fill the inside from below. Once it is full, heavy ones take their place, also
        /// from below. So every weight up to the most has its voxels, give or take one of them.
        /// </summary>
        public void PlaceInto(VoxelVolume volume, GameRules rules)
        {
            volume.Fill(Box, Cover);
            RoundOff(volume);
            CarveFolds(volume);
            VoxelBox inside = Inside;
            int light = rules.Materials.DensityOf(rules.LightCloth);
            int heavy = rules.Materials.DensityOf(rules.HeavyCloth);
            int voxels = VoxelsIn(inside);
            int heavyVoxels = Math.Max(0, Unseen - (voxels * light)) / (heavy - light);
            int filled = Math.Min(voxels, Unseen / light);
            int count = 0;
            for (int y = inside.LowY; y < inside.HighY; y++)
            {
                // Across the bag last, so that a layer that is only half full does not pull to the front or the back.
                for (int x = inside.LowX; x < inside.HighX; x++)
                {
                    for (int z = inside.LowZ; z < inside.HighZ; z++)
                    {
                        volume[x, y, z] = count < heavyVoxels ? rules.HeavyCloth : count < filled ? rules.LightCloth : VoxelVolume.Air;
                        count++;
                    }
                }
            }
        }

        /// <summary>False when the bag, the cloths or their weights have changed since this was saved.</summary>
        public bool FitsInto(BagInterior interior, GameRules rules)
        {
            bool liesInside = false;
            foreach (VoxelBox room in interior.Rooms)
            {
                liesInside |= room.Contains(Box);
            }

            return liesInside && rules.Materials.Has(Cover) && Unseen >= 0 && Unseen <= MostUnseen(rules);
        }

        public void Write(StateWriter writer)
        {
            writer.WriteByte(Cover);
            writer.WriteByte(Creases);
            writer.WriteByte(checked((byte)Box.LowX));
            writer.WriteByte(checked((byte)Box.LowY));
            writer.WriteByte(checked((byte)Box.LowZ));
            writer.WriteByte(checked((byte)Box.HighX));
            writer.WriteByte(checked((byte)Box.HighY));
            writer.WriteByte(checked((byte)Box.HighZ));
            writer.WriteBool(HasUnderside);
            writer.WriteInt(Unseen);
        }

        public static FoldedCloth Read(StateReader reader)
        {
            byte cover = reader.ReadByte();
            byte creases = reader.ReadByte();
            (int lowX, int lowY, int lowZ) = (reader.ReadByte(), reader.ReadByte(), reader.ReadByte());
            (int highX, int highY, int highZ) = (reader.ReadByte(), reader.ReadByte(), reader.ReadByte());
            if (highX - lowX < Smallest || highY - lowY < Smallest || highZ - lowZ < Smallest)
            {
                throw new DataFormatException("A piece of clothing in a bag is too small.");
            }

            return new FoldedCloth(cover, creases, new VoxelBox(lowX, lowY, lowZ, highX, highY, highZ), reader.ReadBool(), reader.ReadInt());
        }

        /// <summary>Takes one voxel off along every edge that can show. What lies behind an edge is still cloth of the outside.</summary>
        private void RoundOff(VoxelVolume volume)
        {
            int top = Box.HighY - 1;
            foreach (int x in new[] { Box.LowX, Box.HighX - 1 })
            {
                volume.Fill(new VoxelBox(x, top, Box.LowZ, x + 1, Box.HighY, Box.HighZ), VoxelVolume.Air);
                volume.Fill(new VoxelBox(x, Box.LowY, Box.LowZ, x + 1, Box.HighY, Box.LowZ + 1), VoxelVolume.Air);
                volume.Fill(new VoxelBox(x, Box.LowY, Box.HighZ - 1, x + 1, Box.HighY, Box.HighZ), VoxelVolume.Air);
            }

            volume.Fill(new VoxelBox(Box.LowX, top, Box.LowZ, Box.HighX, Box.HighY, Box.LowZ + 1), VoxelVolume.Air);
            volume.Fill(new VoxelBox(Box.LowX, top, Box.HighZ - 1, Box.HighX, Box.HighY, Box.HighZ), VoxelVolume.Air);
        }

        /// <summary>
        /// Cuts a groove one voxel deep into the front above every fold. Each fold is two or three voxels
        /// high and stops a little short on one side.
        /// </summary>
        private void CarveFolds(VoxelVolume volume)
        {
            int low = Box.LowY;
            for (int fold = 0; low < Box.HighY; fold++)
            {
                int groove = low + LowestFold + ((Creases >> (fold % 4)) & 1);
                int high = Math.Min(groove, Box.HighY);
                int side = ((Creases >> (4 + (fold % 4))) & 1) == 0 ? Box.LowX + 1 : Box.HighX - 2;
                volume.Fill(new VoxelBox(side, low, Box.LowZ, side + 1, high, Box.LowZ + 1), VoxelVolume.Air);
                if (groove < Box.HighY)
                {
                    volume.Fill(new VoxelBox(Box.LowX, groove, Box.LowZ, Box.HighX, groove + 1, Box.LowZ + 1), VoxelVolume.Air);
                }

                low = groove + 1;
            }
        }

        private static int VoxelsIn(VoxelBox box) => (box.HighX - box.LowX) * (box.HighY - box.LowY) * (box.HighZ - box.LowZ);
    }
}
