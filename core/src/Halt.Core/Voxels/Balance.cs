#nullable enable
using System;

namespace Halt.Core.Voxels
{
    /// <summary>Works out where the weight of a volume sits, from the same voxels that are drawn and cut.</summary>
    public static class Balance
    {
        public static MassMoment Of(VoxelVolume volume, MaterialTable materials) => Of(volume, materials, volume.Bounds);

        /// <summary>Only the voxels inside the box. Places are still counted from the corner of the whole volume.</summary>
        public static MassMoment Of(VoxelVolume volume, MaterialTable materials, VoxelBox box)
        {
            VoxelBox inside = box.ClippedTo(volume.Bounds);
            if (inside.IsEmpty)
            {
                return default;
            }

            long mass = 0;
            long momentX = 0;
            long momentY = 0;
            long momentZ = 0;
            for (int z = inside.LowZ; z < inside.HighZ; z++)
            {
                for (int y = inside.LowY; y < inside.HighY; y++)
                {
                    ReadOnlySpan<byte> row = volume.Row(y, z).Slice(inside.LowX, inside.HighX - inside.LowX);
                    int rowMass = 0;
                    int rowMoment = 0;
                    for (int x = 0; x < row.Length; x++)
                    {
                        int density = materials.DensityOf(row[x]);
                        rowMass += density;
                        rowMoment += density * ((2 * x) + 1);
                    }

                    mass += rowMass;
                    momentX += rowMoment + (2L * inside.LowX * rowMass);
                    momentY += ((2L * y) + 1) * rowMass;
                    momentZ += ((2L * z) + 1) * rowMass;
                }
            }

            return new MassMoment(mass, momentX, momentY, momentZ);
        }

        /// <summary>
        /// How unevenly a plate of this size, in voxels, carries the weight. The volume stands on it
        /// corner to corner. Rounded toward zero, so left and right are treated alike.
        /// </summary>
        public static Lean Lean(MassMoment moment, int sizeX, int sizeZ, int voxelMillimetres) => new Lean(
            Difference(moment.Mass, moment.MomentX, sizeX, voxelMillimetres),
            Difference(moment.Mass, moment.MomentZ, sizeZ, voxelMillimetres));

        private static long Difference(long mass, long moment, int size, int voxelMillimetres)
        {
            if (size < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(size));
            }

            return checked((moment - (mass * size)) * MassMoment.CubicMillimetres(voxelMillimetres)) / (size * MassMoment.DensityPerGram);
        }
    }
}
