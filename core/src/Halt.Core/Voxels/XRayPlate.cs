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
        // The deepest ray adds 255 for each of 256 voxels, which just fits.
        private readonly ushort[] _sums;

        public XRayPlate(VoxelVolume volume, MaterialTable materials)
        {
            Width = volume.SizeX;
            Height = volume.SizeY;
            Slices = volume.SizeZ;
            _sums = new ushort[Width * Height * (Slices + 1)];
            for (int z = 0; z < Slices; z++)
            {
                for (int y = 0; y < Height; y++)
                {
                    ReadOnlySpan<byte> voxels = volume.Row(y, z);
                    ReadOnlySpan<ushort> before = _sums.AsSpan(IndexOf(0, y, z), Width);
                    Span<ushort> after = _sums.AsSpan(IndexOf(0, y, z + 1), Width);
                    for (int x = 0; x < voxels.Length; x++)
                    {
                        after[x] = (ushort)(before[x] + materials.DensityOf(voxels[x]));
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
