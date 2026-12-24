#nullable enable
using System;

namespace Halt.Core.Voxels
{
    /// <summary>
    /// What can be seen looking straight at one side of a volume: the first solid voxel in the way
    /// of each ray. It is a picture of the moment it was made and does not follow later cuts.
    /// Places are the U and V of <see cref="FaceFrame"/>.
    /// </summary>
    public sealed class SurfaceView
    {
        private readonly byte[] _materials;
        private readonly short[] _depths;

        public SurfaceView(VoxelVolume volume, FaceDirection face)
        {
            var frame = new FaceFrame(volume, face);
            Face = face;
            SizeU = frame.SizeU;
            SizeV = frame.SizeV;
            _materials = new byte[SizeU * SizeV];
            _depths = new short[SizeU * SizeV];
            for (int v = 0; v < SizeV; v++)
            {
                for (int u = 0; u < SizeU; u++)
                {
                    int depth = 0;
                    byte voxel = VoxelVolume.Air;
                    while (depth < frame.Depth && (voxel = frame.VoxelAt(u, v, depth)) == VoxelVolume.Air)
                    {
                        depth++;
                    }

                    _materials[u + (v * SizeU)] = voxel;
                    _depths[u + (v * SizeU)] = (short)depth;
                }
            }
        }

        public FaceDirection Face { get; }

        public int SizeU { get; }

        public int SizeV { get; }

        /// <summary>The material the ray hits, or <see cref="VoxelVolume.Air"/> when it goes right through.</summary>
        public byte Material(int u, int v) => _materials[IndexOf(u, v)];

        /// <summary>How many voxels of air the ray crosses first. When it hits nothing, that is the whole volume.</summary>
        public int Depth(int u, int v) => _depths[IndexOf(u, v)];

        private int IndexOf(int u, int v)
        {
            if ((uint)u >= (uint)SizeU || (uint)v >= (uint)SizeV)
            {
                throw new ArgumentOutOfRangeException(nameof(u), "That is outside this side of the volume.");
            }

            return u + (v * SizeU);
        }
    }
}
