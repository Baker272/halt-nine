#nullable enable
using System;
using Halt.Core.Voxels;

namespace HaltNine.Voxel.Meshing
{
    /// <summary>Small helpers for parts of a volume.</summary>
    public static class VoxelBoxes
    {
        /// <summary>The smallest box around the solid voxels in this box. Empty when there are none.</summary>
        public static VoxelBox ShrinkToSolid(this VoxelVolume volume, VoxelBox box)
        {
            int lowX = box.HighX, lowY = box.HighY, lowZ = box.HighZ;
            int highX = box.LowX, highY = box.LowY, highZ = box.LowZ;
            for (int z = box.LowZ; z < box.HighZ; z++)
            {
                for (int y = box.LowY; y < box.HighY; y++)
                {
                    ReadOnlySpan<byte> row = volume.Row(y, z);
                    for (int x = box.LowX; x < box.HighX; x++)
                    {
                        if (row[x] != VoxelVolume.Air)
                        {
                            lowX = Math.Min(lowX, x);
                            lowY = Math.Min(lowY, y);
                            lowZ = Math.Min(lowZ, z);
                            highX = Math.Max(highX, x + 1);
                            highY = Math.Max(highY, y + 1);
                            highZ = Math.Max(highZ, z + 1);
                        }
                    }
                }
            }

            return highX > lowX
                ? new VoxelBox(lowX, lowY, lowZ, highX, highY, highZ)
                : new VoxelBox(box.LowX, box.LowY, box.LowZ, box.LowX, box.LowY, box.LowZ);
        }

        /// <summary>The voxels in the box as a volume of their own.</summary>
        public static VoxelVolume CopyOf(this VoxelVolume volume, VoxelBox box)
        {
            var copy = new VoxelVolume(box.HighX - box.LowX, box.HighY - box.LowY, box.HighZ - box.LowZ);
            for (int z = 0; z < copy.SizeZ; z++)
            {
                for (int y = 0; y < copy.SizeY; y++)
                {
                    for (int x = 0; x < copy.SizeX; x++)
                    {
                        copy[x, y, z] = volume[box.LowX + x, box.LowY + y, box.LowZ + z];
                    }
                }
            }

            return copy;
        }
    }
}
