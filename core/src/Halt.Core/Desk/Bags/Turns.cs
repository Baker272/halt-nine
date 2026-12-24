#nullable enable
using Halt.Core.Voxels;

namespace Halt.Core.Desk.Bags
{
    /// <summary>
    /// Six ways to lay a thing down, one for each order of its sides. All are real quarter turns,
    /// never mirror images. The numbers are stored in saves.
    /// </summary>
    internal static class Turns
    {
        public const int Count = 6;

        // Swapping only two sides would mirror the thing, so from here on one side runs backwards.
        private const int FirstSwap = 3;

        // Which side of the thing points along X, Y and Z of the bag.
        private static readonly int[][] Axes =
        {
            new[] { 0, 1, 2 }, new[] { 1, 2, 0 }, new[] { 2, 0, 1 },
            new[] { 1, 0, 2 }, new[] { 0, 2, 1 }, new[] { 2, 1, 0 },
        };

        public static (int X, int Y, int Z) SizeOf(VoxelVolume volume, int turn)
        {
            int[] axes = Axes[turn];
            return (Side(volume, axes[0]), Side(volume, axes[1]), Side(volume, axes[2]));
        }

        public static VoxelVolume Turned(VoxelVolume volume, int turn)
        {
            if (turn == 0)
            {
                return volume;
            }

            int[] axes = Axes[turn];
            (int sizeX, int sizeY, int sizeZ) = SizeOf(volume, turn);
            var result = new VoxelVolume(sizeX, sizeY, sizeZ);
            var from = new int[3];
            for (int z = 0; z < sizeZ; z++)
            {
                from[axes[2]] = z;
                for (int y = 0; y < sizeY; y++)
                {
                    from[axes[1]] = y;
                    for (int x = 0; x < sizeX; x++)
                    {
                        from[axes[0]] = turn >= FirstSwap ? sizeX - 1 - x : x;
                        result[x, y, z] = volume[from[0], from[1], from[2]];
                    }
                }
            }

            return result;
        }

        private static int Side(VoxelVolume volume, int axis) =>
            axis == 0 ? volume.SizeX : axis == 1 ? volume.SizeY : volume.SizeZ;
    }
}
