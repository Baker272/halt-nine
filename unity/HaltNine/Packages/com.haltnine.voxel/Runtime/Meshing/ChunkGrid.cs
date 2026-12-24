#nullable enable
using System;
using System.Collections.Generic;
using Halt.Core.Voxels;

namespace HaltNine.Voxel.Meshing
{
    /// <summary>
    /// Divides a volume into chunks that are meshed one by one, so that a cut rebuilds only the
    /// chunks it touches. Chunks at the high ends may be smaller.
    /// </summary>
    public sealed class ChunkGrid
    {
        public const int ChunkSide = 32;

        private readonly VoxelBox _bounds;
        private readonly int _countX;
        private readonly int _countY;
        private readonly int _countZ;

        public ChunkGrid(VoxelVolume volume)
        {
            _bounds = volume.Bounds;
            _countX = ChunksIn(volume.SizeX);
            _countY = ChunksIn(volume.SizeY);
            _countZ = ChunksIn(volume.SizeZ);
        }

        public int Count => _countX * _countY * _countZ;

        /// <summary>The voxels of one chunk. Mesh them with <see cref="GreedyMesher.Build(VoxelVolume, VoxelBox)"/>.</summary>
        public VoxelBox BoxOf(int chunk)
        {
            if ((uint)chunk >= (uint)Count)
            {
                throw new ArgumentOutOfRangeException(nameof(chunk));
            }

            int x = chunk % _countX * ChunkSide;
            int y = chunk / _countX % _countY * ChunkSide;
            int z = chunk / (_countX * _countY) * ChunkSide;
            return new VoxelBox(x, y, z, x + ChunkSide, y + ChunkSide, z + ChunkSide).ClippedTo(_bounds);
        }

        /// <summary>
        /// The chunks to mesh again after the voxels in this box changed, lowest first. A voxel also
        /// hides and shades the faces of its neighbours, so a change at the edge of a chunk counts
        /// for the chunk next to it as well.
        /// </summary>
        public List<int> Touching(VoxelBox changed)
        {
            var chunks = new List<int>();
            if (changed.ClippedTo(_bounds).IsEmpty)
            {
                return chunks;
            }

            VoxelBox reach = new VoxelBox(
                changed.LowX - 1, changed.LowY - 1, changed.LowZ - 1, changed.HighX + 1, changed.HighY + 1, changed.HighZ + 1)
                .ClippedTo(_bounds);
            for (int z = reach.LowZ / ChunkSide; z <= (reach.HighZ - 1) / ChunkSide; z++)
            {
                for (int y = reach.LowY / ChunkSide; y <= (reach.HighY - 1) / ChunkSide; y++)
                {
                    for (int x = reach.LowX / ChunkSide; x <= (reach.HighX - 1) / ChunkSide; x++)
                    {
                        chunks.Add(x + (_countX * (y + (_countY * z))));
                    }
                }
            }

            return chunks;
        }

        private static int ChunksIn(int side) => (side + ChunkSide - 1) / ChunkSide;
    }
}
