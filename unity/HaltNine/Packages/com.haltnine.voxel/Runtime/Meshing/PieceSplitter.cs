#nullable enable
using System;
using System.Collections.Generic;
using Halt.Core.Voxels;

namespace HaltNine.Voxel.Meshing
{
    /// <summary>
    /// Breaks the box that a cut removed into uneven pieces. The same box and seed always break the
    /// same way, so a saved desk can lay the same pieces out again. This is for looks only.
    /// </summary>
    public static class PieceSplitter
    {
        private const int Shortest = 3;
        private const int Longest = 6;

        /// <summary>The pieces that hold anything solid, pulled in to what they hold. Ask before the box is cut out.</summary>
        /// <param name="seed">Take it from how many cuts came before, never from the rolls of the rules.</param>
        public static List<VoxelBox> Split(VoxelVolume volume, VoxelBox removed, int seed)
        {
            var random = new Random(seed);
            VoxelBox box = removed.ClippedTo(volume.Bounds);
            var pieces = new List<VoxelBox>();
            foreach ((int lowZ, int highZ) in Lengths(box.LowZ, box.HighZ, random))
            {
                foreach ((int lowY, int highY) in Lengths(box.LowY, box.HighY, random))
                {
                    // Every row breaks in other places, so the pieces do not look like tiles.
                    foreach ((int lowX, int highX) in Lengths(box.LowX, box.HighX, random))
                    {
                        VoxelBox piece = volume.ShrinkToSolid(new VoxelBox(lowX, lowY, lowZ, highX, highY, highZ));
                        if (!piece.IsEmpty)
                        {
                            pieces.Add(piece);
                        }
                    }
                }
            }

            return pieces;
        }

        private static List<(int Low, int High)> Lengths(int low, int high, Random random)
        {
            var lengths = new List<(int, int)>();
            while (high - low > Longest)
            {
                int next = low + random.Next(Shortest, Longest + 1);
                if (high - next < Shortest)
                {
                    next = high - Shortest;
                }

                lengths.Add((low, next));
                low = next;
            }

            if (high > low)
            {
                lengths.Add((low, high));
            }

            return lengths;
        }
    }
}
