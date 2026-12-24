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
        public const int SmallestStoredSize = (7 * sizeof(byte)) + sizeof(int);

        private const int Thinnest = 3;

        /// <param name="cover">The id of the material that shows.</param>
        /// <param name="unseen">The weight of the folds inside, as densities added up. See <see cref="MassMoment.Mass"/>.</param>
        public FoldedCloth(byte cover, VoxelBox box, int unseen)
        {
            Cover = cover;
            Box = box;
            Unseen = unseen;
        }

        public byte Cover { get; }

        public VoxelBox Box { get; }

        public int Unseen { get; }

        private VoxelBox Inside => new VoxelBox(Box.LowX + 1, Box.LowY + 1, Box.LowZ + 1, Box.HighX - 1, Box.HighY - 1, Box.HighZ - 1);

        /// <summary>The most that can be folded inside.</summary>
        public int MostUnseen(GameRules rules) => VoxelsIn(Inside) * rules.Materials.DensityOf(rules.HeavyCloth);

        public FoldedCloth With(int unseen) => new FoldedCloth(Cover, Box, unseen);

        public MassMoment MomentIn(GameRules rules)
        {
            var alone = new VoxelVolume(Box.HighX - Box.LowX, Box.HighY - Box.LowY, Box.HighZ - Box.LowZ);
            new FoldedCloth(Cover, alone.Bounds, Unseen).PlaceInto(alone, rules);
            return Balance.Of(alone, rules.Materials).Moved(Box.LowX, Box.LowY, Box.LowZ);
        }

        /// <summary>
        /// Light folds fill the inside from below. Once it is full, heavy ones take their place, also
        /// from below. So every weight up to the most has its voxels, give or take one of them.
        /// </summary>
        public void PlaceInto(VoxelVolume volume, GameRules rules)
        {
            volume.Fill(Box, Cover);
            VoxelBox inside = Inside;
            int light = rules.Materials.DensityOf(rules.LightCloth);
            int heavy = rules.Materials.DensityOf(rules.HeavyCloth);
            int voxels = VoxelsIn(inside);
            int heavyVoxels = Math.Max(0, Unseen - (voxels * light)) / (heavy - light);
            int filled = Math.Min(voxels, Unseen / light);
            int count = 0;
            for (int y = inside.LowY; y < inside.HighY; y++)
            {
                for (int z = inside.LowZ; z < inside.HighZ; z++)
                {
                    for (int x = inside.LowX; x < inside.HighX; x++)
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
            writer.WriteByte(checked((byte)Box.LowX));
            writer.WriteByte(checked((byte)Box.LowY));
            writer.WriteByte(checked((byte)Box.LowZ));
            writer.WriteByte(checked((byte)Box.HighX));
            writer.WriteByte(checked((byte)Box.HighY));
            writer.WriteByte(checked((byte)Box.HighZ));
            writer.WriteInt(Unseen);
        }

        public static FoldedCloth Read(StateReader reader)
        {
            byte cover = reader.ReadByte();
            (int lowX, int lowY, int lowZ) = (reader.ReadByte(), reader.ReadByte(), reader.ReadByte());
            (int highX, int highY, int highZ) = (reader.ReadByte(), reader.ReadByte(), reader.ReadByte());
            if (highX - lowX < Thinnest || highY - lowY < Thinnest || highZ - lowZ < Thinnest)
            {
                throw new DataFormatException("A piece of clothing in a bag is too thin.");
            }

            return new FoldedCloth(cover, new VoxelBox(lowX, lowY, lowZ, highX, highY, highZ), reader.ReadInt());
        }

        private static int VoxelsIn(VoxelBox box) => (box.HighX - box.LowX) * (box.HighY - box.LowY) * (box.HighZ - box.LowZ);
    }
}
