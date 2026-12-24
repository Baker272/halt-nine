#nullable enable
using System;

namespace Halt.Core.Voxels
{
    /// <summary>
    /// The X-ray image of a volume, seen from the front. The rules and the screen both read this,
    /// so the picture can never disagree with the case. The screen only adds colour.
    /// </summary>
    public sealed class XRayPlate
    {
        // Density added up from the front to the slice before z, so any range is one subtraction.
        private readonly int[] _sums;

        public XRayPlate(VoxelVolume volume, MaterialTable materials)
        {
            Width = volume.SizeX;
            Height = volume.SizeY;
            Slices = volume.SizeZ;
            _sums = new int[Width * Height * (Slices + 1)];
            for (int z = 0; z < Slices; z++)
            {
                for (int y = 0; y < Height; y++)
                {
                    for (int x = 0; x < Width; x++)
                    {
                        byte voxel = volume[x, y, z];
                        int density = voxel == VoxelVolume.Air ? 0 : materials[voxel].Density;
                        _sums[IndexOf(x, y, z + 1)] = _sums[IndexOf(x, y, z)] + density;
                    }
                }
            }
        }

        public int Width { get; }

        public int Height { get; }

        public int Slices { get; }

        /// <summary>How much the ray at (x, y) passes through between two slices. The far slice is not included.</summary>
        public int Density(int x, int y, int fromSlice, int toSlice)
        {
            if ((uint)x >= (uint)Width || (uint)y >= (uint)Height || fromSlice < 0 || toSlice > Slices || fromSlice > toSlice)
            {
                throw new ArgumentOutOfRangeException(nameof(x), "That is outside the plate.");
            }

            return _sums[IndexOf(x, y, toSlice)] - _sums[IndexOf(x, y, fromSlice)];
        }

        private int IndexOf(int x, int y, int slice) => x + (Width * (y + (Height * slice)));
    }
}
