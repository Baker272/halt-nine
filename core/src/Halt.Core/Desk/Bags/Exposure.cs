#nullable enable
using System;
using Halt.Core.Voxels;

namespace Halt.Core.Desk.Bags
{
    /// <summary>
    /// Which voxels of a volume lie open to the air around it, also through holes. That is all
    /// anyone can see of it from any side, so it decides what a player has found.
    /// </summary>
    internal sealed class Exposure
    {
        private const byte Solid = 0;
        private const byte Air = 1;
        private const byte OpenAir = 2;

        private readonly VoxelVolume _volume;
        private readonly byte[] _cells;
        private readonly int _stepY;
        private readonly int _stepZ;

        public Exposure(VoxelVolume volume)
        {
            _volume = volume;

            // One layer of air all round, so that every side can be reached.
            _stepY = volume.SizeX + 2;
            _stepZ = _stepY * (volume.SizeY + 2);
            _cells = new byte[_stepZ * (volume.SizeZ + 2)];
            _cells.AsSpan().Fill(Air);
            for (int z = 0; z < volume.SizeZ; z++)
            {
                for (int y = 0; y < volume.SizeY; y++)
                {
                    ReadOnlySpan<byte> row = volume.Row(y, z);
                    int start = IndexOf(0, y, z);
                    for (int x = 0; x < row.Length; x++)
                    {
                        _cells[start + x] = row[x] == VoxelVolume.Air ? Air : Solid;
                    }
                }
            }

            Flood();
        }

        public bool IsExposed(int x, int y, int z) => IsExposed(IndexOf(x, y, z));

        public int CountExposed(VoxelBox box)
        {
            int count = 0;
            for (int z = box.LowZ; z < box.HighZ; z++)
            {
                for (int y = box.LowY; y < box.HighY; y++)
                {
                    for (int x = box.LowX; x < box.HighX; x++)
                    {
                        count += IsExposed(x, y, z) ? 1 : 0;
                    }
                }
            }

            return count;
        }

        /// <summary>
        /// The volume as it looks from outside. Everything that cannot be seen, rooms included, is
        /// filled with one material, so the copy gives nothing away.
        /// </summary>
        public VoxelVolume SeenVolume(byte filler)
        {
            VoxelVolume seen = _volume.Clone();
            for (int z = 0; z < seen.SizeZ; z++)
            {
                for (int y = 0; y < seen.SizeY; y++)
                {
                    int start = IndexOf(0, y, z);
                    for (int x = 0; x < seen.SizeX; x++)
                    {
                        if (_cells[start + x] != OpenAir && !IsExposed(start + x))
                        {
                            seen[x, y, z] = filler;
                        }
                    }
                }
            }

            return seen;
        }

        private bool IsExposed(int at) =>
            _cells[at] == Solid &&
            (_cells[at - 1] == OpenAir || _cells[at + 1] == OpenAir || _cells[at - _stepY] == OpenAir ||
            _cells[at + _stepY] == OpenAir || _cells[at - _stepZ] == OpenAir || _cells[at + _stepZ] == OpenAir);

        private void Flood()
        {
            var waiting = new int[_cells.Length];
            int count = 0;
            Reach(0);
            while (count > 0)
            {
                // A step over the edge of a row lands in the outer layer on the other side. That
                // layer is all open air, so it does no harm.
                int at = waiting[--count];
                Reach(at - 1);
                Reach(at + 1);
                Reach(at - _stepY);
                Reach(at + _stepY);
                Reach(at - _stepZ);
                Reach(at + _stepZ);
            }

            void Reach(int at)
            {
                if ((uint)at < (uint)_cells.Length && _cells[at] == Air)
                {
                    _cells[at] = OpenAir;
                    waiting[count++] = at;
                }
            }
        }

        private int IndexOf(int x, int y, int z) => x + 1 + (_stepY * (y + 1)) + (_stepZ * (z + 1));
    }
}
